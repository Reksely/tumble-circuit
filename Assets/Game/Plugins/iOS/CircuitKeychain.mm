#import <Foundation/Foundation.h>
#import <Security/Security.h>
#include <string.h>
#include <mutex>
#import <TargetConditionals.h>

// Legacy macOS Keychain ignores the SecItem no-UI option. Scope its separate
// interaction switch to our serialized operations; restore the prior value.
static std::mutex TCStorageMutex;
class TCStorageScope {
    std::lock_guard<std::mutex> lock;
#if TARGET_OS_OSX
    Boolean previous=true;
    bool restore=false;
#endif
public:
    TCStorageScope() : lock(TCStorageMutex) {
#if TARGET_OS_OSX
        if (SecKeychainGetUserInteractionAllowed(&previous)==errSecSuccess) {
            restore=SecKeychainSetUserInteractionAllowed(false)==errSecSuccess;
        }
#endif
    }
    ~TCStorageScope() {
#if TARGET_OS_OSX
        if(restore) SecKeychainSetUserInteractionAllowed(previous);
#endif
    }
};

static NSMutableDictionary *TCQuery(const char *account) {
    return [@{(__bridge id)kSecClass: (__bridge id)kSecClassGenericPassword,
              (__bridge id)kSecAttrService: @"com.courierclub.tumblecircuit",
              (__bridge id)kSecAttrAccount: [NSString stringWithUTF8String:account],
              (__bridge id)kSecUseAuthenticationUI: (__bridge id)kSecUseAuthenticationUIFail} mutableCopy];
}
extern "C" __attribute__((visibility("default"))) int TCKeychainWrite(const char *account, const char *value) {
    @autoreleasepool {
        TCStorageScope scope;
        if (!account || !value) return errSecParam;
        NSMutableDictionary *query = TCQuery(account);
        NSData *data = [[NSString stringWithUTF8String:value] dataUsingEncoding:NSUTF8StringEncoding];
        NSDictionary *attributes = @{(__bridge id)kSecValueData:data};
        OSStatus status = SecItemUpdate((__bridge CFDictionaryRef)query, (__bridge CFDictionaryRef)attributes);
        if (status == errSecItemNotFound) {
            [query removeObjectForKey:(__bridge id)kSecUseAuthenticationUI];
            query[(__bridge id)kSecValueData] = data;
            query[(__bridge id)kSecAttrAccessible] = (__bridge id)kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly;
            status = SecItemAdd((__bridge CFDictionaryRef)query, NULL);
        }
        return (int)status;
    }
}
extern "C" __attribute__((visibility("default"))) int TCKeychainRead(const char *account, unsigned char *buffer, int capacity) {
    @autoreleasepool {
        TCStorageScope scope;
        if (!account || !buffer || capacity < 1) return errSecParam;
        NSMutableDictionary *query = TCQuery(account);
        query[(__bridge id)kSecReturnData] = @YES;
        query[(__bridge id)kSecMatchLimit] = (__bridge id)kSecMatchLimitOne;
        CFTypeRef result = NULL;
        OSStatus status = SecItemCopyMatching((__bridge CFDictionaryRef)query, &result);
        if (status != errSecSuccess) return (int)status;
        NSData *data = CFBridgingRelease(result);
        if (data.length >= (NSUInteger)capacity) return errSecBufferTooSmall;
        memcpy(buffer, data.bytes, data.length); buffer[data.length] = 0;
        return 0;
    }
}
extern "C" __attribute__((visibility("default"))) int TCKeychainDelete(const char *account) {
    @autoreleasepool {
        TCStorageScope scope;
        if (!account) return errSecParam;
        OSStatus status = SecItemDelete((__bridge CFDictionaryRef)TCQuery(account));
        return status == errSecItemNotFound ? 0 : (int)status;
    }
}
