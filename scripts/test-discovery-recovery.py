"""Offline fault injection; never opens a real network socket."""
import sys, unittest, types
from pathlib import Path
from unittest.mock import Mock, patch
sys.path.insert(0,str(Path(sys.argv.pop(1)).resolve()))
import mdns

class Recovery(unittest.TestCase):
    def owner(self): return types.SimpleNamespace(interface_index=7,sock=Mock())
    def error(self):
        e=OSError('unreachable');e.winerror=10065;return e
    def test_retry_schedule_and_success(self):
        o=self.owner()
        with patch.object(mdns.time,'monotonic',return_value=30):
            for delay in (1,2,4,8,8):
                self.assertTrue(mdns._mdns_link_failure(o,self.error()))
                self.assertEqual(o._mdns_retry_at,30+delay)
            mdns._mdns_link_works(o)
            self.assertIsNone(o._mdns_retry_at)
            self.assertEqual(o._send_failures,0)
    def test_unrelated_error(self):
        self.assertFalse(mdns._mdns_link_failure(self.owner(),OSError('other')))
    def test_manual_request_is_worker_owned(self):
        with patch.object(mdns,'open_socket',side_effect=[Mock(),Mock()]) as opened:
            owner=mdns.Browser('_airdrop._tcp.local',7)
            old=owner.sock
            snap=mdns.discovery_snapshot(True)
            self.assertTrue(snap[0]['resetPending'])
            opened.assert_called_once_with(7)
            self.assertTrue(mdns._mdns_retry_socket(owner,2,Mock()))
            old.close.assert_called_once()
            self.assertFalse(mdns.discovery_snapshot()[0]['resetPending'])
            owner.close()
    def test_failed_reset_keeps_previous_socket(self):
        o=self.owner();o._reset_requested=True
        with patch.object(mdns,'open_socket',side_effect=OSError('offline')):
            self.assertFalse(mdns._mdns_retry_socket(o,2,Mock()))
            o.sock.close.assert_not_called()
            self.assertGreater(o._mdns_retry_delay,0)

unittest.main()
