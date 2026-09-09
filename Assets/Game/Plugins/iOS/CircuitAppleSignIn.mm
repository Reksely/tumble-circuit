#import <AuthenticationServices/AuthenticationServices.h>
#import <UIKit/UIKit.h>
extern "C" void UnitySendMessage(const char *, const char *, const char *);

@interface TCAppleAuthorization : NSObject <ASAuthorizationControllerDelegate, ASAuthorizationControllerPresentationContextProviding>
@property(nonatomic,copy) NSString *callbackObject;
@property(nonatomic,strong) ASAuthorizationController *controller;
@end
static TCAppleAuthorization *activeAppleAuthorization;
@implementation TCAppleAuthorization
- (ASPresentationAnchor)presentationAnchorForAuthorizationController:(ASAuthorizationController *)controller {
    for(UIScene *scene in UIApplication.sharedApplication.connectedScenes)
        if([scene isKindOfClass:UIWindowScene.class] && scene.activationState==UISceneActivationStateForegroundActive)
            for(UIWindow *window in ((UIWindowScene *)scene).windows) if(window.isKeyWindow)return window;
    return nil;
}
- (void)finish:(NSDictionary *)result {
    NSData *data=[NSJSONSerialization dataWithJSONObject:result options:0 error:nil];
    NSString *json=[[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding];
    UnitySendMessage(self.callbackObject.UTF8String,"OnAppleAuthorization",json.UTF8String);
    self.controller=nil;activeAppleAuthorization=nil;
}
- (void)authorizationController:(ASAuthorizationController *)controller didCompleteWithAuthorization:(ASAuthorization *)authorization {
    if(![authorization.credential isKindOfClass:ASAuthorizationAppleIDCredential.class]){[self finish:@{@"error":@"APPLE_SIGN_IN_FAILED"}];return;}
    ASAuthorizationAppleIDCredential *credential=authorization.credential;
    NSString *token=[[NSString alloc] initWithData:credential.identityToken encoding:NSUTF8StringEncoding];
    if(token.length)[self finish:@{@"identityToken":token}];else [self finish:@{@"error":@"APPLE_SIGN_IN_FAILED"}];
}
- (void)authorizationController:(ASAuthorizationController *)controller didCompleteWithError:(NSError *)error {
    [self finish:@{@"error":error.code==ASAuthorizationErrorCanceled?@"APPLE_SIGN_IN_CANCELLED":@"APPLE_SIGN_IN_FAILED"}];
}
@end
extern "C" void TCAppleSignIn(const char *callbackObject,const char *nonce) {
    NSString *target=[NSString stringWithUTF8String:callbackObject];
    NSString *challenge=[NSString stringWithUTF8String:nonce];
    dispatch_async(dispatch_get_main_queue(),^{
        if(activeAppleAuthorization){UnitySendMessage(target.UTF8String,"OnAppleAuthorization","{\"error\":\"SIGN_IN_BUSY\"}");return;}
        activeAppleAuthorization=[TCAppleAuthorization new];activeAppleAuthorization.callbackObject=target;
        ASAuthorizationAppleIDRequest *request=[[ASAuthorizationAppleIDProvider new] createRequest];
        request.nonce=challenge;
        // The verified stable subject is enough; no email or name is requested.
        ASAuthorizationController *controller=[[ASAuthorizationController alloc] initWithAuthorizationRequests:@[request]];
        activeAppleAuthorization.controller=controller;controller.delegate=activeAppleAuthorization;controller.presentationContextProvider=activeAppleAuthorization;
        [controller performRequests];
    });
}
