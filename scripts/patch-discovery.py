import pathlib, sys, logging, time
mdns=pathlib.Path(sys.argv[1])/'mdns.py'
engine=pathlib.Path(sys.argv[1])/'engine.py'
# Harmony diagnostic overlay on the #431 socket owner state machine.
text = mdns.read_text(encoding='utf-8')
if 'def _mdns_retry_socket(' not in text:
    sys.exit("Apply patch-engine.py with #431 first")
if 'def discovery_snapshot(' not in text:
    def inject(anchor, replacement, count=1):
        global text
        if text.count(anchor)!=count:
            sys.exit(f"discovery diagnostic anchor moved: {anchor}")
        text=text.replace(anchor,replacement)
    inject("class Browser:", """import weakref
_discovery_owners = weakref.WeakSet()


def discovery_snapshot(reset=False):
    owners = list(_discovery_owners)
    if reset:
        for owner in owners:
            owner._reset_requested = True
    now = time.monotonic()
    return [dict(role=type(o).__name__, interface=o.interface_index,
                 failures=getattr(o, '_send_failures', 0),
                 workerAlive=o.thread.is_alive() if hasattr(o, 'thread') else o.sock.fileno() != -1,
                 lastSendAge=now-getattr(o, '_last_send_ok', now),
                 retryDelay=getattr(o, '_mdns_retry_delay', 0.0),
                 resetPending=getattr(o, '_reset_requested', False)) for o in owners]


class Browser:""")
    inject("self.sock = open_socket(interface_index)", "self.sock = open_socket(interface_index)\n        _discovery_owners.add(self)",2)
    inject("    previous = getattr(owner, '_mdns_retry_delay', 0.0)", """    owner._send_failures = getattr(owner, '_send_failures', 0) + 1
    previous = getattr(owner, '_mdns_retry_delay', 0.0)""")
    inject("def _mdns_link_works(owner):", """def _mdns_link_works(owner):
    owner._send_failures = 0""")
    inject("self.sock.sendto(packet, target)", "self.sock.sendto(packet, target)\n            self._last_send_ok = time.monotonic()")
    inject("    due = getattr(owner, '_mdns_retry_at', None)", """    if getattr(owner, '_reset_requested', False):
        owner._reset_requested = False
        owner._mdns_retry_at = time.monotonic()
    due = getattr(owner, '_mdns_retry_at', None)""")
    inject("                _mdns_link_works(self)", "                self._last_send_ok = time.monotonic()\n                _mdns_link_works(self)")
    mdns.write_text(text,encoding='utf-8')
text = engine.read_text(encoding='utf-8')
if "do == 'discovery-status'" not in text:
    old = "        if do == 'look':"
    assert old in text
    text = text.replace(old, "        if do == 'discovery-status':\n            self.events.say('discovery-health', sockets=mdns.discovery_snapshot(bool(command.get('reset'))))\n        elif do == 'look':", 1)
    engine.write_text(text, encoding='utf-8')
