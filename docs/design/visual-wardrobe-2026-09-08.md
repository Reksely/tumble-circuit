# Visual wardrobe

Shop and Customize use the lobby's outlined display font, bordered gradient panels and bright selection colors. The left collection grid shows six actual model renders per page; the animated full-size preview remains on the right. Cards show the item name and its real equipped, owned, free or currency-price state. Larger collections have page controls; empty owned categories lead to the shop.

Thumbnails compose the candidate item with the currently equipped body, paint and wearables. Character and headwear cards face forward; backpack cards face backward. The full-size backpack preview also turns around, and returning home restores the front view. Preview composition copies equipment, and purchasing/equipping still uses the existing ownership-checked backend flow.

An isolated off-screen camera renders one 192×192 image per frame. A 48-image least-recently-used cache distinguishes all equipment and camera-side combinations, retaining roughly 6.75 MiB of color pixel data plus rendering overhead. Abandoned requests are skipped, visual-only models are removed after capture, and the studio/cache are destroyed with the component. Actual GPU rendering is verified in the signed native player; headless tests cover real-asset composition, profile immutability and cache separation.

This pass improves cosmetic browsing. It does not replace the remaining event, party, results and progression interface work, nor establish overall production or App Store readiness.
