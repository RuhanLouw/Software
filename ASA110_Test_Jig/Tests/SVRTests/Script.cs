//#!/usr/bin/env python3

//using EFDataAccessLibrary.Enums;
//using Microsoft.Extensions.FileSystemGlobbing.Internal;
//using System;
//using System.Threading;
//using System.Web.Helpers;

//import argparse
//import binascii
//import os
//import re
//import subprocess
//import tempfile
//import time
//import struct
//import json
//from zlib import crc32

//from ftdi.controller import FtdiController
//from ftdi.finder import FtdiFinder
//from openocd.openocd import OpenOcd
//from test import Test


//class TagCRC :
//    def __init__(self, complete_buffer = None):
//        self.crc = 0
//        if complete_buffer is not None:
//            self.update(complete_buffer)
//            self.finish()

//    def update(self, msg):
//        self.crc = crc32(msg, self.crc)
//        return self

//    def finish(self):
//        if self.crc < 0:
//            self.crc = self.crc % (1 << 32)  # unsigned, please prog
//        return self.crc

//    def get(self):
//        return self.crc



//def parse_args():
//    parser = argparse.ArgumentParser(description = "Utility for programming and resetting devices using OpenOCD and FTDI.")
//    parser.add_argument('-p', '--program', action = 'store_true', help = "Program the device using OpenOCD.")
//    parser.add_argument('-r', '--reset', action = 'store_true', help = "Reset the device using FTDI.")

//    parser.add_argument('-t1', '--test1', action = 'store_true', help = "Run test set 1.")
//    parser.add_argument('-t2', '--test2', action = 'store_true', help = "Run test set 2 - deep sleep")
//    parser.add_argument('-t3', '--test3', action = 'store_true', help = "Run test set 3 - hibernate")
//    parser.add_argument('-t4', '--test4', action = 'store_true', help = "Run test set 4 - BLE advertising with console turned off")
//    parser.add_argument('-t5', '--test5', action = 'store_true', help = "Run test set 5 - Flash tests")
//    parser.add_argument('-t6', '--test6', action = 'store_true', help = "Run test set 6 - Boot into main slot")

//    parser.add_argument('-tf', '--test-output', action = 'store', type = str, help = "File output for test results.")

//    parser.add_argument('--clear-all-flash', action = 'store_true', help = "Clear all flash before programming.")
//    parser.add_argument('--clear-control-block', action = 'store_true', help = "Clear the control block (forces boot from slot 1).")

//    parser.add_argument('--mac', action = 'store', type = str, help = "MAC address to program CMT Tag with.")
//    parser.add_argument('--key', action = 'store', type = str, help = "Tag secret key")

//    parser.add_argument('--example-test', action = 'store_true', help = "Run Tests")
//    parser.add_argument('--read-mac', action = 'store_true', help = "Read mac address")
//    parser.add_argument('--read-key', action = 'store_true', help = "Read key")

//    parser.add_argument('--disable-swd', action = 'store_true', help = "Disable SWD port.")

//    return parser.parse_args()

//# Given a series of hex characters that may or may not contain
//# colons, return a bytearray represented by the hex.
//def hex_to_bytes(hex_string, expected_bin_length, debug_string):
//    # If nothing was given, raise an error
//    if not hex_string:
//    raise Exception(f"No {debug_string} specified")

//    # put the string in a standard format: lowercase, and strip
//    # colons, if any
//    stripped_string = re.sub(":", "", hex_string).lower()

//    # convert from hex to bytes
//    try:
//        retval = binascii.unhexlify(stripped_string)
//    except Exception as e:
//        raise Exception(f"Bad {debug_string} '{hex_string}': {e}")

//    # ensure we got the correct number of bytes
//    if len(retval) != expected_bin_length:
//        raise Exception(f"Bad {debug_string} '{hex_string}': " +
//                        f"need {expected_bin_length} bytes, got {len(retval)}")

//    return retval

//def bytes_to_hex(inb, separator = ''):
//    return separator.join(['{:02x}'.format(b) for b in bytearray(inb)])

//    def write_dict_to_json(data_dict, filename):
//    """
//    Writes a Python dictionary to a JSON file.

//    Args:
//        data_dict (dict): The dictionary to be saved.
//        filename (str): The name of the file to write to.
//    """
//    try:
//        # Open the file in write mode ('w')
//        with open(filename, 'w') as json_file:
//            # Use json.dump() to write the dictionary to the file.
//            # The 'indent' parameter makes the JSON file more human-readable.
//            json.dump(data_dict, json_file, indent = 4, default = str)
//        print(f"Dictionary successfully written to '{filename}'")
//    except IOError as e:
//        print(f"An error occurred while writing the file: {e}")

//class Programmer :
//    openocd: OpenOcd

//    def __init__(self, args):
//        self.args = args
//        self.openocd = OpenOcd(args)

//    def program_image(self):
//        ret = self.openocd.program(clear_all_flash = self.args.clear_all_flash)

//        print(f'{"Failed" if ret else "Done"} programming.')
//        if ret:
//            exit(1)

//    def reset_device(self):
//        # find ftdi device
//        devices = FtdiFinder().enumerate(only_422 = True)

//        if not len(devices):
//            print("No FTDI devices found.")
//            exit(1)

//        configstr = devices[0]['config']

//        with FtdiController(configstr) as device:
//            print("resetting device")
//            # reset device
//            device.reset(wait = 0.1)


//    def read_mac_from_flash(self):
//        return bytes(reversed(self.openocd.read_bytes_from_flash('super_flash_user_cm0', 0, 6)))

//    def read_key_from_flash(self):
//        return self.openocd.read_bytes_from_flash('super_flash_user_cm0', 0x08, 16)

//    def read_mac(self):
//        # Try to read the MAC address out of memory
//        current_mac_bin = self.read_mac_from_flash()
//        print("Read MAC from device flash: " +
//              bytes_to_hex(current_mac_bin, separator = ':'))

//        new_mac_bin = None
//        if self.args.mac:
//            new_mac_bin = hex_to_bytes(self.args.mac, 6, "MAC address")

//        # If there's no MAC already programmed and none was provided,
//# throw an error
//        if current_mac_bin == binascii.unhexlify('000000000000') and not new_mac_bin:
//raise Exception("In-flash mac address is 000000000000: Please specify one to use with --mac")

//        if new_mac_bin and new_mac_bin != current_mac_bin:
//            print("Changing MAC address to: " +
//                  bytes_to_hex(new_mac_bin, separator = ':'))
//        else:
//            print("Not changing already-programmed MAC address: " +
//                  bytes_to_hex(current_mac_bin, separator = ':'))

//        return new_mac_bin or current_mac_bin

//    def read_key(self):
//        # Try to read the current key out of flash
//        current_key_bin = self.read_key_from_flash()
//        print(f"Read KEY from device flash: {bytes_to_hex(current_key_bin)}")

//        new_key_bin = None
//        if self.args.key:
//            new_key_bin = hex_to_bytes(self.args.key, 6, "tag key")
//            print(f"Using given tag key: {bytes_to_hex(new_key_bin)}")
//        else:
//            print(f"Not changing already-programmed tag key: {bytes_to_hex(current_key_bin)}")

//        return new_key_bin or current_key_bin


//    def program_sflash(self):
//        mac_bin = self.read_mac()
//        key_bin = self.read_key()

//        # Write the MAC address and the secret key into sflash.
//        with tempfile.NamedTemporaryFile(mode = 'wb') as flashfile:
//            # offset 0: mac address plus 2 bytes padding
//            assert len(mac_bin) == 6
//            flashfile.write(bytearray(reversed(mac_bin)))
//            flashfile.write(b'\0\0')

//            # offset 8: key
//            assert len(key_bin) == 16
//            flashfile.write(key_bin)

//            flashfile.flush()
//            print(f'write {flashfile.name}')
//            self.openocd.write_to_flash(flashfile.name)




//if __name__ == "__main__":
//    args = parse_args()

//    if args.example_test:
//        print("Success")
//        exit(0)

//    # program: call openocd bash command
//    programmer = Programmer(args)

//    if args.program:
//        programmer.reset_device()
//        time.sleep(0.1)
//        programmer.program_image()

//    if args.reset:
//        programmer.reset_device()
//        time.sleep(1)

//    if args.read_mac:
//        programmer.read_mac()

//    if args.read_key:
//        programmer.read_key()

//    if args.mac and args.key:
//programmer.reset_device()
//        time.sleep(1)
//        programmer.program_sflash()

//    if args.disable_swd:
//        programmer.reset_device()
//        programmer.openocd.disable_swd()

//    if not(args.test1 or args.test2 or args.test3 or args.test4 or args.test5 or args.test6):
//        exit(0)

//    def reset():
//        programmer.reset_device()
//        test = Test()
//        test.lookfor(pattern = r'Welcome', timeout = 5)
//        test.lookfor(pattern = r'TEST:>', timeout = 5)
//        test.delay(1)
//        test.send('\n \n \n')
//        test.stop()

//    fw_major = 5
//    fw_minor = 1
//    fw_build = 32767
//    desired_nv_flags = 1
//    nv_flags_command = struct.pack("<BB", 24, desired_nv_flags)

//    ## Test Set 1
//    if args.test1:
//        tests = [
//            { 'cmd': 'A', 'exp': r'AP', },
//            # { 'cmd': 'a', 'exp': r'aP', },
//            # { 'cmd': 'a', 'exp': r'aP', 'pre': ignoreFATAL, 'post': restoreFATAL},
//            { 'cmd': 'C', 'exp': r'C0', },
//            { 'cmd': 'F', 'exp': r'Fc228[0-9A-Fa-f]{2},P', },
//            { 'cmd': 'K', 'exp': r'K[0-9A-Fa-f]{44}', },
//            { 'cmd': 'M', 'exp': r'M[0-9A-Fa-f]{12}', },
//            { 'cmd': 'L', 'exp': r'LP', },
//            { 'cmd': 'l', 'exp': r'lP', },
//            { 'cmd': 'S', 'exp': r'SP', },
//            { 'cmd': 's', 'exp': r'sP', },
//            { 'cmd': 'V', 'exp': r'V(\d+)', },
//            { 'cmd': '?', 'exp': r'\?F', },
//            { 'cmd': 'T', 'exp': r'TP', },
//            { 'cmd': 't', 'exp': r'tP', },
//            # these two will be repeated if an ammeter is available:
//            { 'cmd': 'D', 'exp': r'DP', 'reset':True, },
//            { 'cmd': 'H', 'exp': r'HP', 'reset':True, },
//            # # disables UART, side effects to immediate hibernation; requires reset
//            { 'cmd': 'c', 'exp': r'cP', 'reset':True, },
//            {
//    'cmd': 'y1', 'exp': r'y1Fownmagic\d+,\d+,(\d+),\d+,\d+,(\d+)',
//              'checker': lambda m, l: m[1] == str(fw_build) and m[2] == '12'},
//            {
//    'cmd': 'y2', 'exp': r'y2P\d+,\d+,(\d+),\d+,\d+,(\d+)',
//              'checker': lambda m, l: m[1] == str(fw_build) and m[2] == '4'},
//        ]

//        reset()

//        for i, t in enumerate(tests):
//            test = Test()
//            test.send(t['cmd'])
//            tests[i]['res'] = bool(test.lookfor(pattern = t['exp'], timeout = 4, checker = t.get('checker')))
//            test.stop()

//            if t.get('reset'):
//                reset()

//        tr = Test()
//        # start the BLE beacon test
//        tr.send('B')
//        tr.lookfor(pattern = r'BP', timeout = 2)
//        # disable the console
//        tr.send('c')
//        tr.lookfor(pattern = r'cP', timeout = 2)

//        # try to send another command, this should fail since console is now disabled.
//# try asking for mac addr and reset stream to fail on mac addr prints
//        tr.send('M')
//        # tr.resetFailPatterns(failpats=[r'FATAL', r'M[0-9A-Fa-f]{12}'])
//        tr.send('M')
//        tr.delay(2)
//        tr.stop()
//        # tr.resetFailPatterns(failpats=[r'FATAL'])
        
//        write_dict_to_json(tests, args.test_output)


//    ## Test Set 2-4
//# TODO: measure currents


//    def test_current(*, commands):
//        reset()

//        t = Test()
//        for c in commands:
//            t.send(c)
//            t.lookfor(pattern = rf'{c}P', timeout = 1)
//        t.delay(0.5)
//        t.stop()

//        print('Start Current Measurement')

//    if args.test2:
//        # measure deepsleep
//        test_current(commands = ['D'])

//    if args.test3:
//        # measure hibernation
//        test_current(commands = ['H'])

//    if args.test4:
//        # measure ble adv with console turned off sleep
//        test_current(commands = ['B', 'c'])

//    # measure ble adv without console turned off
//# test_current(commands=['B'])


//## Test Set 5
//    if args.test5:
//        reset()

//        tests = [
//            { 'cmd': 'T', 'exp': r'TP', 'to': 2, },
//            { 'cmd': 'F', 'exp': r'Flash Timeout', 'to': 30, },
//            { 'cmd': 't', 'exp': r'tP', 'to': 2, },
//            { 'cmd': 'F', 'exp': r'Fc228[0-9A-Fa-f]{2},P', 'to': 2, },
//            { 'cmd': f'g write {nv_flags_command.hex()}', 'exp': r'gP', 'to': 2, },
//        ]

//        for i, t in enumerate(tests):
//            test = Test()
//            test.send(t['cmd'])
//            tests[i]['res'] = bool(test.lookfor(pattern = t['exp'], timeout = t['to'], checker = t.get('checker')))
//            test.stop()

//        write_dict_to_json(tests, args.test_output)

//        # tr = Test()
//# tr.send('T')
//# tr.lookfor(pattern=r'TP', timeout=2)
//# tr.send('F')
//# tr.lookfor(pattern=r'Flash Timeout', timeout=30)
//# tr.send('t')
//# tr.lookfor(pattern=r'tP', timeout=2)
//# tr.send('F')
//# tr.lookfor(pattern=r'Fc228[0-9A-Fa-f]{2},P', timeout=2)

//# { 'cmd': f'g write {nv_flags_command.hex()}', 'exp': r'gP', },
//# tr.send(f'g write {nv_flags_command.hex()}')
//# tr.lookfor(pattern=r'gP', timeout=2)

//# TODO: ota

//# def serota_info(m, l):
//# slot = int(m[1], 0)
//# buffer_size = int(m[2], 16)
//# return slot, buffer_size

//# tr.send('serota info')
//# slot, buffer_size = tr.lookfor(pattern=r'slot: (\d).*buffer size: 0x([\dabcdef]+)', timeout=5, checker=serota_info)

//# tr.send('console set-timeout 0xfffff')

//# # TODO: get image_data from s3://cmt-build/iot-firmware/mcu-firmware/{fwname}/main/
//# # TODO: image_data = tarfile.open(fileobj=tar_fh).extractfile(str(slot)).read()
//# print('buffer_size', buffer_size)
//# print('slot', slot)
//# print('data', len(image_data))

//# tr.send('serota erase')
//# tr.lookfor(pattern=r'Progflash erase', timeout=20)

//# row_size = 512 + 4
//# row_count = int(buffer_size / row_size)
//# chunksize = row_count * row_size

//# offset = 0
//# remaining = len(image_data)
//# while remaining:
//#if chunksize > remaining:
//# chunksize = remaining
//# tr.send(f'serota send {chunksize}')
//# tr.lookfor(pattern=r'OK, proceed with 0x([\dabcdef]+) bytes', timeout=5)
//# chunk = image_data[offset:offset+chunksize]

//#     # the apollo does not have input dma; if it did, we probably would not need
//#     # this code which intentionally slows down transmission
//# subchunks = [ chunk[i:i+32] for i in range(0,len(chunk),32)]
//# for schunk in subchunks:
//# tr.send(raw=schunk)
//# tr.delay(duration=0.001)

//# def get_crc(m, l):
//# rx_crc = int(m[2], 16)
//# own_crc = TagCRC(chunk).get()
//# assert rx_crc == own_crc, f'rx_crc {rx_crc:x} own_crc {own_crc:x}'

//# rx_crc  = tr.lookfor(pattern='Received 0x([\dabcdef]+) bytes, crc32: 0x([\dabcdef]+)', timeout=20, checker=get_crc)

//# tr.send('serota store')
//# tr.lookfor(pattern='Stored', timeout=20)
//# offset += chunksize
//# remaining -= chunksize

//# tr.send('serota crc')

//# tr.lookfor(pattern=r'slot.*crc32: 0x([\dabcdef]+)', timeout=10, checker=lambda m,l: print(f'whole slot crc: {int(m[1], 16):x}'))

//# tr.send('serota flip')
//# tr.lookfor(pattern=r'Marked slot \d pending', timeout=10)

//# ota done

//    if args.test6:
//        tr.send('Z')
//        tr.lookfor(pattern='TEST:ZP', timeout=5)

//        tr.lookfor(pattern=r'PingPongBoot', timeout=10)
//        tr.lookfor(pattern=r'Bootloader', timeout=10)

//        def validate_build(m, l):
//            return int(m[1]) == fw_build

//        tr.lookfor(pattern=r'SW Build # (\d+)', timeout=5, checker=validate_build)

//        def validate_version(m, l):
//            return int(m[1]) == fw_major and int(m[2]) == fw_minor

//        tr.lookfor(pattern=r'SW Version (\d+)\.(\d+)', timeout=5)

//        tr.lookfor(pattern=r'sigfox_no: (\d+)', timeout=5)

//        tr.stop()

//# print(json.dumps(tests, indent=2, default=str))

//# open ftdi serial

