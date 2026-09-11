#import <AuthenticationServices/AuthenticationServices.h>
#import <UIKit/UIKit.h>
extern "C" void UnitySendMessage(const char *, const char *, const char *);

// System-browser OAuth for the Supabase Google flow. ASWebAuthenticationSession shares
// Safari's cookies and is Apple's sanctioned replacement for an in-app webview; the
// callback returns through the app's registered URL scheme.
@interface TCWebAuthorization : NSObject <ASWebAuthenticationPresentationContextProviding>
@property(nonatomic,copy) NSString *callbackObject;
@property(nonatomic,strong) ASWebAuthenticationSession *session;
@end
static TCWebAuthorization *activeWebAuthorization;
@implementation TCWebAuthorization
- (ASPresentationAnchor)presentationAnchorForWebAuthenticationSession:(ASWebAuthenticationSession *)session {
    for(UIScene *scene in UIApplication.sharedApplication.connectedScenes)
        if([scene isKindOfClass:UIWindowScene.class] && scene.activationState==UISceneActivationStateForegroundActive)
            for(UIWindow *window in ((UIWindowScene *)scene).windows) if(window.isKeyWindow)return window;
    return UIApplication.sharedApplication.windows.firstObject;
}
- (void)finish:(NSDictionary *)result {
    NSData *data=[NSJSONSerialization dataWithJSONObject:result options:0 error:nil];
    NSString *json=[[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding];
    UnitySendMessage(self.callbackObject.UTF8String,"OnWebAuthorization",json.UTF8String);
    self.session=nil;if(activeWebAuthorization==self)activeWebAuthorization=nil;
}
@end
extern "C" void TCWebAuthStart(const char *callbackObject,const char *url,const char *callbackScheme) {
    NSString *target=[NSString stringWithUTF8String:callbackObject];
    NSURL *authorize=[NSURL URLWithString:[NSString stringWithUTF8String:url]];
    NSString *scheme=[NSString stringWithUTF8String:callbackScheme];
    dispatch_async(dispatch_get_main_queue(),^{
        if(activeWebAuthorization){UnitySendMessage(target.UTF8String,"OnWebAuthorization","{\"error\":\"SIGN_IN_BUSY\"}");return;}
        if(!authorize){UnitySendMessage(target.UTF8String,"OnWebAuthorization","{\"error\":\"WEB_AUTH_FAILED\"}");return;}
        TCWebAuthorization *authorization=[TCWebAuthorization new];authorization.callbackObject=target;
        activeWebAuthorization=authorization;
        ASWebAuthenticationSession *session=[[ASWebAuthenticationSession alloc] initWithURL:authorize callbackURLScheme:scheme
            completionHandler:^(NSURL *callback,NSError *error){
                if(callback.absoluteString.length){[authorization finish:@{@"url":callback.absoluteString}];return;}
                BOOL cancelled=error&&[error.domain isEqualToString:ASWebAuthenticationSessionErrorDomain]&&error.code==ASWebAuthenticationSessionErrorCodeCanceledLogin;
                [authorization finish:@{@"error":cancelled?@"WEB_AUTH_CANCELLED":@"WEB_AUTH_FAILED"}];
            }];
        authorization.session=session;session.presentationContextProvider=authorization;
        // Google's existing Safari session is reused so a returning player does not retype
        // a password; Supabase still issues a fresh code bound to this attempt's verifier.
        session.prefersEphemeralWebBrowserSession=NO;
        if(![session start])[authorization finish:@{@"error":@"WEB_AUTH_FAILED"}];
    });
}
extern "C" void TCWebAuthCancel(void) {
    dispatch_async(dispatch_get_main_queue(),^{ [activeWebAuthorization.session cancel]; });
}
