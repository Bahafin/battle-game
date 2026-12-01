// Share sheet and in-app review prompt for Unity (iOS only).
//   Refought_ShareText(text)   opens the system share sheet with a piece of text
//   Refought_RequestReview()   asks StoreKit to show the rating prompt (the system decides whether it appears)
#import <UIKit/UIKit.h>
#import <StoreKit/StoreKit.h>

static UIWindow* RefoughtKeyWindow(void) {
    for (UIScene* scene in [UIApplication sharedApplication].connectedScenes) {
        if ([scene isKindOfClass:[UIWindowScene class]] && scene.activationState == UISceneActivationStateForegroundActive) {
            for (UIWindow* window in ((UIWindowScene*)scene).windows) {
                if (window.isKeyWindow) return window;
            }
        }
    }
    return nil;
}

extern "C" {

void Refought_ShareText(const char* text) {
    if (text == NULL) return;
    NSString* message = [NSString stringWithUTF8String:text];
    dispatch_async(dispatch_get_main_queue(), ^{
        UIWindow* window = RefoughtKeyWindow();
        UIViewController* top = window.rootViewController;
        while (top.presentedViewController) top = top.presentedViewController;
        if (top == nil) return;
        UIActivityViewController* sheet = [[UIActivityViewController alloc] initWithActivityItems:@[message] applicationActivities:nil];
        // iPad shows the sheet as a popover and needs somewhere to point at.
        sheet.popoverPresentationController.sourceView = top.view;
        sheet.popoverPresentationController.sourceRect = CGRectMake(CGRectGetMidX(top.view.bounds), CGRectGetMaxY(top.view.bounds) - 20, 1, 1);
        sheet.popoverPresentationController.permittedArrowDirections = UIPopoverArrowDirectionDown;
        [top presentViewController:sheet animated:YES completion:nil];
    });
}

void Refought_RequestReview(void) {
    dispatch_async(dispatch_get_main_queue(), ^{
        if (@available(iOS 14.0, *)) {
            for (UIScene* scene in [UIApplication sharedApplication].connectedScenes) {
                if ([scene isKindOfClass:[UIWindowScene class]] && scene.activationState == UISceneActivationStateForegroundActive) {
                    [SKStoreReviewController requestReviewInScene:(UIWindowScene*)scene];
                    return;
                }
            }
        } else {
            [SKStoreReviewController requestReview];
        }
    });
}

}
