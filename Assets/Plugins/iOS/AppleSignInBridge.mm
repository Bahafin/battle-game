// Sign in with Apple for Unity: returns the identity token (a JWT) to C#.
// Result is sent to the named GameObject's OnAppleResult as "ok:<token>", "cancelled" or "error:<code>".
// The token is never logged.
#import <UIKit/UIKit.h>
#import <AuthenticationServices/AuthenticationServices.h>

extern void UnitySendMessage(const char* obj, const char* method, const char* msg);

API_AVAILABLE(ios(13.0))
@interface RefoughtAppleSignIn : NSObject <ASAuthorizationControllerDelegate, ASAuthorizationControllerPresentationContextProviding>
@property(nonatomic, copy) NSString* objectName;
@property(nonatomic, strong) ASAuthorizationController* controller;
@end

static RefoughtAppleSignIn* gActive = nil;

@implementation RefoughtAppleSignIn

- (void)send:(NSString*)message {
    UnitySendMessage([self.objectName UTF8String], "OnAppleResult", [message UTF8String]);
    gActive = nil;
}

- (void)authorizationController:(ASAuthorizationController*)controller didCompleteWithAuthorization:(ASAuthorization*)authorization API_AVAILABLE(ios(13.0)) {
    if ([authorization.credential isKindOfClass:[ASAuthorizationAppleIDCredential class]]) {
        ASAuthorizationAppleIDCredential* cred = (ASAuthorizationAppleIDCredential*)authorization.credential;
        NSString* token = cred.identityToken ? [[NSString alloc] initWithData:cred.identityToken encoding:NSUTF8StringEncoding] : nil;
        if (token.length > 0) { [self send:[@"ok:" stringByAppendingString:token]]; return; }
    }
    [self send:@"error:no_token"];
}

- (void)authorizationController:(ASAuthorizationController*)controller didCompleteWithError:(NSError*)error API_AVAILABLE(ios(13.0)) {
    if (error.code == ASAuthorizationErrorCanceled) { [self send:@"cancelled"]; return; }
    [self send:[NSString stringWithFormat:@"error:%ld", (long)error.code]];
}

- (ASPresentationAnchor)presentationAnchorForAuthorizationController:(ASAuthorizationController*)controller API_AVAILABLE(ios(13.0)) {
    for (UIScene* scene in [UIApplication sharedApplication].connectedScenes) {
        if ([scene isKindOfClass:[UIWindowScene class]]) {
            for (UIWindow* w in ((UIWindowScene*)scene).windows) if (w.isKeyWindow) return w;
        }
    }
    return [UIApplication sharedApplication].windows.firstObject;
}

@end

extern "C" void Refought_AppleSignIn(const char* gameObjectName) {
    NSString* name = [NSString stringWithUTF8String:gameObjectName];
    if (@available(iOS 13.0, *)) {
        dispatch_async(dispatch_get_main_queue(), ^{
            RefoughtAppleSignIn* h = [RefoughtAppleSignIn new];
            h.objectName = name;
            gActive = h; // keep alive until the callback
            ASAuthorizationAppleIDRequest* req = [[ASAuthorizationAppleIDProvider new] createRequest];
            req.requestedScopes = @[]; // no name or email: the game only needs the stable account id
            h.controller = [[ASAuthorizationController alloc] initWithAuthorizationRequests:@[req]];
            h.controller.delegate = h;
            h.controller.presentationContextProvider = h;
            [h.controller performRequests];
        });
    } else {
        UnitySendMessage([name UTF8String], "OnAppleResult", "error:ios_too_old");
    }
}
