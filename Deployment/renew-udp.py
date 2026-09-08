#!/usr/bin/env python3
"""Renew only this beta's UDP leases; never replace another LAN client's mapping."""
import argparse
import datetime
import ipaddress
import socket
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import xml.etree.ElementTree as ET


class MappingError(Exception):
    pass


def private_ipv4(value):
    address = ipaddress.IPv4Address(value)
    if not address.is_private or address.is_loopback or address.is_unspecified:
        raise argparse.ArgumentTypeError('Expected private LAN IPv4')
    return str(address)


def same_router(url, gateway):
    parsed = urllib.parse.urlparse(url)
    if parsed.scheme != 'http' or parsed.hostname != gateway or parsed.username or parsed.password:
        raise MappingError('Router discovery returned an unexpected control URL')
    return url


def request(url, body=None, headers=None):
    # Do not use an ambient HTTP proxy for a private router control request.
    opener = urllib.request.build_opener(urllib.request.ProxyHandler({}))
    req = urllib.request.Request(url, data=body, headers=headers or {})
    try:
        with opener.open(req, timeout=5) as response:
            return ET.fromstring(response.read(262144))
    except urllib.error.HTTPError as error:
        try:
            fault = ET.fromstring(error.read(262144))
            code = next((x.text for x in fault.iter() if x.tag.split('}')[-1] == 'errorCode'), 'unknown')
        except ET.ParseError:
            code = 'unknown'
        raise MappingError('UPnP fault ' + code) from None


def call(control, service, action, values):
    envelope = ET.Element('{http://schemas.xmlsoap.org/soap/envelope/}Envelope', {'{http://schemas.xmlsoap.org/soap/envelope/}encodingStyle': 'http://schemas.xmlsoap.org/soap/encoding/'})
    body = ET.SubElement(envelope, '{http://schemas.xmlsoap.org/soap/envelope/}Body')
    operation = ET.SubElement(body, '{' + service + '}' + action)
    for key, value in values.items():
        ET.SubElement(operation, key).text = str(value)
    result = request(control, ET.tostring(envelope, encoding='utf-8', xml_declaration=True), {'Content-Type': 'text/xml; charset="utf-8"', 'SOAPAction': '"' + service + '#' + action + '"'})
    return {x.tag.split('}')[-1]: x.text for x in result.iter() if len(x) == 0}


def discover(gateway):
    locations = set()
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM, socket.IPPROTO_UDP) as udp:
        udp.settimeout(0.5)
        udp.setsockopt(socket.IPPROTO_IP, socket.IP_MULTICAST_TTL, 2)
        packet = 'M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: "ssdp:discover"\r\nMX: 2\r\nST: urn:schemas-upnp-org:device:InternetGatewayDevice:1\r\n\r\n'
        udp.sendto(packet.encode('ascii'), ('239.255.255.250', 1900))
        deadline = time.monotonic() + 3
        while time.monotonic() < deadline:
            try:
                data, peer = udp.recvfrom(65535)
            except socket.timeout:
                continue
            if peer[0] != gateway:
                continue
            headers = dict(line.split(':', 1) for line in data.decode('utf-8', errors='replace').split('\r\n') if ':' in line)
            for key, value in headers.items():
                if key.lower() == 'location':
                    locations.add(same_router(value.strip(), gateway))
    for location in sorted(locations):
        document = request(location)
        base = next((x.text for x in document.iter() if x.tag.split('}')[-1] == 'URLBase' and x.text), location)
        for item in document.iter():
            if item.tag.split('}')[-1] != 'service':
                continue
            fields = {x.tag.split('}')[-1]: x.text for x in item}
            kind = fields.get('serviceType', '')
            if kind not in ['urn:schemas-upnp-org:service:' + name + ':' + version for name in ['WANIPConnection', 'WANPPPConnection'] for version in ['1', '2']]:
                continue
            control = same_router(urllib.parse.urljoin(base, fields.get('controlURL', '')), gateway)
            try:
                external = call(control, kind, 'GetExternalIPAddress', {})['NewExternalIPAddress']
                if not ipaddress.IPv4Address(external).is_global:
                    continue
                return control, kind, external
            except (MappingError, ValueError, KeyError):
                continue
    raise MappingError('No connected public-IPv4 IGD found at the configured gateway')


def mapping(control, service, port):
    try:
        return call(control, service, 'GetSpecificPortMappingEntry', {'NewRemoteHost': '', 'NewExternalPort': port, 'NewProtocol': 'UDP'})
    except MappingError as error:
        if str(error) == 'UPnP fault 714':
            return None
        raise


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--gateway', required=True, type=private_ipv4)
    parser.add_argument('--client', required=True, type=private_ipv4)
    parser.add_argument('--public-ip', required=True, type=ipaddress.IPv4Address)
    parser.add_argument('--capacity', type=int, choices=range(1, 9), default=2)
    parser.add_argument('--renew', action='store_true', help='Renew leases; otherwise read-only check')
    args = parser.parse_args()
    control, service, external = discover(args.gateway)
    if external != str(args.public_ip):
        print('TC_UDP_PUBLIC_IP_CHANGED update TC_SERVER_HOST and drain/restart allocator before new matches', flush=True)
        return 2
    ports = range(57770, 57770 + args.capacity)
    # Check the entire range before modifying any entry.
    existing = {port: mapping(control, service, port) for port in ports}
    for port, current in existing.items():
        if current and (current.get('NewInternalClient') != args.client or current.get('NewInternalPort') != str(port)):
            raise MappingError('Conflicting UDP mapping at port ' + str(port) + '; untouched')
    for port in ports:
        if args.renew:
            call(control, service, 'AddPortMapping', {'NewRemoteHost': '', 'NewExternalPort': port, 'NewProtocol': 'UDP', 'NewInternalPort': port, 'NewInternalClient': args.client, 'NewEnabled': 1, 'NewPortMappingDescription': 'Tumble Circuit beta', 'NewLeaseDuration': 86400})
        current = mapping(control, service, port)
        if not current or current.get('NewInternalClient') != args.client or current.get('NewInternalPort') != str(port) or current.get('NewEnabled') != '1':
            raise MappingError('UDP mapping missing or inactive at port ' + str(port))
    expires = datetime.datetime.now(datetime.timezone.utc) + datetime.timedelta(seconds=86400)
    suffix = ' lease_until=' + expires.isoformat() if args.renew else ' read_only'
    print('TC_UDP_MAPPINGS_OK ports=' + ','.join(map(str, ports)) + suffix, flush=True)
    return 0


if __name__ == '__main__':
    try:
        sys.exit(main())
    except (MappingError, OSError, ET.ParseError, ValueError) as error:
        print('TC_UDP_RENEW_FAILED ' + (str(error) if isinstance(error, MappingError) else type(error).__name__), file=sys.stderr)
        sys.exit(1)
