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
    def test_three_failures_reopen_same_interface(self):
        o=self.owner();old=o.sock;fresh=Mock()
        with patch.object(mdns,'open_socket',return_value=fresh) as opened:
            for _ in range(2):mdns._reopen_after_failures(o,self.error(),2)
            opened.assert_not_called();mdns._reopen_after_failures(o,self.error(),2)
            opened.assert_called_once_with(7);old.close.assert_called_once();self.assertIs(o.sock,fresh)
    def test_gap_limits_retries(self):
        o=self.owner()
        with patch.object(mdns,'open_socket',side_effect=OSError('offline')) as opened,patch.object(mdns.time,'monotonic',return_value=100):
            for _ in range(100):mdns._reopen_after_failures(o,self.error(),2)
            self.assertEqual(opened.call_count,1);o.sock.close.assert_not_called()
    def test_unrelated_errors_do_not_reopen(self):
        with patch.object(mdns,'open_socket') as opened:
            for _ in range(20):mdns._reopen_after_failures(self.owner(),OSError('unrelated'),2)
            opened.assert_not_called()
    def test_manual_request_is_worker_owned(self):
        o=self.owner();o._reset_requested=True
        with patch.object(mdns,'open_socket',return_value=Mock()) as opened:
            mdns._manual_discovery_reset(o,2);opened.assert_called_once_with(7)
            self.assertFalse(o._reset_requested)

unittest.main()
