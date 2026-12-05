import pathlib, sys, logging, time
mdns=pathlib.Path(sys.argv[1])/'mdns.py'
engine=pathlib.Path(sys.argv[1])/'engine.py'
# #263: after Windows left Modern Standby the radio was restarted while the
# client and engine were frozen, so the engine kept its mDNS sockets from the
# old awdl0.  Every multicast send then failed with WinError 10065 for hours:
# the PC could still find and send to an iPhone (unicast TCP worked), but its
# own announcements never went out and no iPhone listed it.  A few failed sends
# in a row now reopen the socket on the same interface (at most every 10 s).
text = mdns.read_text(encoding='utf-8')
if 'def _reopen_after_failures(' not in text:
    reopen_pairs = [
        (
            'class Announcer:\n',
            'REOPEN_AFTER_FAILURES = 3\n'
            'REOPEN_GAP_S = 10.0\n\n\n'
            'def _reopen_after_failures(owner, error, timeout):\n'
            '    """Count a failed send; reopen owner.sock once failures pile up."""\n'
            '    if getattr(error, "winerror", None) not in (10049, 10050, 10051, 10065):\n'
            '        return\n'
            '    owner._send_failures = getattr(owner, "_send_failures", 0) + 1\n'
            '    now = time.monotonic()\n'
            '    if (owner._send_failures < REOPEN_AFTER_FAILURES\n'
            '            or now - getattr(owner, "_reopened_at", float("-inf")) < REOPEN_GAP_S):\n'
            '        return\n'
            '    owner._reopened_at = now\n'
            '    try:\n'
            '        fresh = open_socket(owner.interface_index)\n'
            '    except OSError as reopen_error:\n'
            "        logging.warning('mdns: could not reopen the socket on interface %d: %s',\n"
            '                        owner.interface_index, reopen_error)\n'
            '        return\n'
            '    fresh.settimeout(timeout)\n'
            '    old, owner.sock = owner.sock, fresh\n'
            '    try:\n'
            '        old.close()\n'
            '    except OSError:\n'
            '        pass\n'
            "    logging.info('mdns: reopened the socket on interface %d after %d failed sends',\n"
            '                 owner.interface_index, owner._send_failures)\n'
            '    owner._send_failures = 0\n\n\n'
            'class Announcer:\n',
        ),
        (
            "            except OSError as error:\n"
            "                logging.warning('mdns: query failed: %s', error)\n",
            "                self._send_failures = 0\n"
            "            except OSError as error:\n"
            "                logging.warning('mdns: query failed: %s', error)\n"
            "                _reopen_after_failures(self, error, QUERY_PERIOD_S)\n",
        ),
        (
            "            self.sock.sendto(packet, target)\n"
            "        except OSError as error:\n"
            "            logging.warning('mdns: send failed: %s', error)",
            "            self.sock.sendto(packet, target)\n"
            "            self._send_failures = 0\n"
            "        except OSError as error:\n"
            "            logging.warning('mdns: send failed: %s', error)\n"
            "            _reopen_after_failures(self, error, ANNOUNCE_PERIOD_S)",
        ),
    ]
    for old, new in reopen_pairs:
        if text.count(old) != 1:
            sys.exit(f'mdns.py reopen: {old[:60]!r} moved; update patch-engine.py')
        text = text.replace(old, new, 1)
    mdns.write_text(text, encoding='utf-8')
    print('mdns.py: reopen the socket after repeated send failures')


# Harmony: socket work stays on each mDNS worker; never restart radio/TCP transfers.
text = mdns.read_text(encoding='utf-8')
if 'def discovery_snapshot(' not in text:
    text = text.replace('class Browser:', "import weakref\n_discovery_owners = weakref.WeakSet()\n\ndef discovery_snapshot(reset=False):\n    owners = list(_discovery_owners)\n    for owner in owners:\n        if reset:\n            owner._reset_requested = True\n    now = time.monotonic()\n    return [dict(role=type(o).__name__, interface=o.interface_index,\n                 failures=getattr(o, '_send_failures', 0),\n                 workerAlive=o.thread.is_alive() if hasattr(o, 'thread') else o.sock.fileno() != -1,\n                 lastSendAge=now-getattr(o, '_last_send_ok', now),\n                 resetPending=getattr(o, '_reset_requested', False)) for o in owners]\n\ndef _manual_discovery_reset(owner, timeout):\n    if not getattr(owner, '_reset_requested', False):\n        return\n    owner._reset_requested = False\n    error = OSError('manual discovery reset')\n    error.winerror = 10065\n    owner._send_failures = REOPEN_AFTER_FAILURES\n    _reopen_after_failures(owner, error, timeout)\n\nclass Browser:", 1)
    text = text.replace('        if time.monotonic() - self._last_asked >= QUERY_PERIOD_S:', '        _manual_discovery_reset(self, QUERY_PERIOD_S)\n        if time.monotonic() - self._last_asked >= QUERY_PERIOD_S:')
    text = text.replace('self.sock = open_socket(interface_index)', 'self.sock = open_socket(interface_index)\n        _discovery_owners.add(self)')
    text = text.replace('self._send_failures = 0', 'self._send_failures = 0\n                self._last_send_ok = time.monotonic()', 1)
    # Announcer uses a different indentation than Browser's try block.
    text = text.replace('            self._send_failures = 0\n        except OSError', '            self._send_failures = 0\n            self._last_send_ok = time.monotonic()\n        except OSError')
    text = text.replace('while not self.stopping.is_set():', 'while not self.stopping.is_set():\n            _manual_discovery_reset(self, ANNOUNCE_PERIOD_S)')
    mdns.write_text(text, encoding='utf-8')
text = engine.read_text(encoding='utf-8')
if "do == 'discovery-status'" not in text:
    old = "        if do == 'look':"
    assert old in text
    text = text.replace(old, "        if do == 'discovery-status':\n            self.events.say('discovery-health', sockets=mdns.discovery_snapshot(bool(command.get('reset'))))\n        elif do == 'look':", 1)
    engine.write_text(text, encoding='utf-8')
