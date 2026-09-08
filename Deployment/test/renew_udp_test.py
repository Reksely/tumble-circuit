import contextlib
import importlib.util
import io
from pathlib import Path
import unittest
from unittest.mock import patch

spec = importlib.util.spec_from_file_location('renew_udp', Path(__file__).parents[1] / 'renew-udp.py')
renew = importlib.util.module_from_spec(spec)
spec.loader.exec_module(renew)
argv = ['renew-udp.py', '--gateway', '192.168.2.1', '--client', '192.168.2.21', '--public-ip', '70.49.32.47', '--renew']


class RenewalTests(unittest.TestCase):
    def test_conflicting_second_port_prevents_all_mutations(self):
        def entry(control, service, port):
            return {'NewInternalClient': '192.168.2.99' if port == 57771 else '192.168.2.21', 'NewInternalPort': str(port), 'NewEnabled': '1'}
        with patch('sys.argv', argv), patch.object(renew, 'discover', return_value=('control', 'service', '70.49.32.47')), patch.object(renew, 'mapping', side_effect=entry), patch.object(renew, 'call') as call:
            with self.assertRaisesRegex(renew.MappingError, 'Conflicting'):
                renew.main()
            call.assert_not_called()

    def test_changed_public_ip_does_not_change_mappings(self):
        with patch('sys.argv', argv), patch.object(renew, 'discover', return_value=('control', 'service', '70.49.32.48')), patch.object(renew, 'call') as call, contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(renew.main(), 2)
            call.assert_not_called()

    def test_renews_only_requested_udp_range(self):
        def entry(control, service, port):
            return {'NewInternalClient': '192.168.2.21', 'NewInternalPort': str(port), 'NewEnabled': '1'}
        with patch('sys.argv', argv), patch.object(renew, 'discover', return_value=('control', 'service', '70.49.32.47')), patch.object(renew, 'mapping', side_effect=entry), patch.object(renew, 'call') as call, contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(renew.main(), 0)
            self.assertEqual(call.call_count, 2)
            self.assertEqual([c.args[3]['NewExternalPort'] for c in call.call_args_list], [57770, 57771])
            for c in call.call_args_list:
                self.assertEqual(c.args[2], 'AddPortMapping')
                self.assertEqual(c.args[3]['NewProtocol'], 'UDP')
                self.assertEqual(c.args[3]['NewLeaseDuration'], 86400)


if __name__ == '__main__':
    unittest.main()
