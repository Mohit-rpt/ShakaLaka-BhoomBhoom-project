# Store listing

This is the working copy of the Google Play listing. The in-app release module
(`ShakaLaka.Release.StoreListing`) holds the same text so the listing cannot drift from what the
release validator checks. `Shaka Laka > Release > Export Privacy Policy and Store Listing`
regenerates both files.

## App name (22/30 characters)

Shaka Laka Bhoom Bhoom

## Short description (70/80 characters)

Draw a creature, meet it in your room, and keep every friend you make.

## Full description

Draw with your finger, then meet the creature you made.

Shaka Laka Bhoom Bhoom turns a child's drawing into a 3D friend. Sketch a monster, a dragon or
something nobody has ever seen, tap Use it, and the app works out which friend you drew. The
creature appears, turns around so you can see it, and can be placed on the floor of your own room
with augmented reality.

WHAT YOU CAN DO
- Draw with a finger, choosing colours and brush sizes, with undo and clear.
- Send the drawing to your drawing helper so it can be recognised.
- Meet the matched 3D creature and watch it move.
- Put the creature in your room with AR, drag it, pinch to resize it, twist to turn it, and put it
  back where it started.
- Save favourites in My creations, open them again later, and delete the ones you no longer want.
- Ask a grown-up to change the drawing-helper address, text size or motion in Settings.

MADE FOR SMALL HANDS
- Big buttons with generous touch targets.
- A larger-text option and a reduced-motion option.
- Friendly messages instead of error codes when the helper or the internet is unavailable.

WHAT YOU NEED
- An Android phone with a camera.
- Augmented reality needs a phone that supports ARCore. On other phones you can still draw, meet
  your creature and save it.
- Recognition needs the drawing helper: a small computer on your home network, set up by a
  grown-up. Without it the app still lets you draw and shows a friend you can play with.

PRIVACY
- No accounts, no ads and no analytics.
- Drawings are saved only on your phone.
- When you tap Use it, the drawing is sent to your drawing helper and then to Google's Gemini API
  so it can be recognised. The helper keeps the drawing only in memory for that request.
- The camera is used only while you are placing a creature in your room; no photos or videos are
  saved or sent.

Shaka Laka Bhoom Bhoom is made for children and their grown-ups.

## Declarations for Play Console

| Question | Answer |
| --- | --- |
| Category | Educational (alternative: Entertainment) |
| Ads | No |
| In-app purchases | No |
| Accounts | No |
| Sign-in required | No |
| Target audience | Children and families; complete the Families policy |
| Content rating | Complete the questionnaire honestly; no violence, gambling, ads or user-generated content sharing |
| Data safety | Drawings are collected only when the child taps **Use it**, sent to the developer's helper and Google Gemini for the core feature, not shared for advertising, not sold; users can delete drawings in the app |
| Permissions | Camera (AR placement), internet (helper). No location, contacts, microphone or storage-wide access |
| Privacy policy | Public HTTPS URL required; see `docs/PRIVACY_POLICY.md` |

## Graphics and other store assets

None of these exist yet. Play will not publish without at least the icon and the phone
screenshots, so they are release blockers even though no code is missing.

- [ ] App icon, 512 x 512 PNG, no transparency.
- [ ] Feature graphic, 1024 x 500 PNG or JPEG.
- [ ] At least 2 (up to 8) phone screenshots, 16:9 or 9:16, at least 1080 px on the long edge.
- [ ] Optional 7-inch and 10-inch tablet screenshots if the app is offered on tablets.
- [ ] Short video (optional) showing draw → meet → place.
- [ ] Store listing translation, if shipping outside English.

The screenshots must show the real app. There is no rendered screen in the authoring environment,
so they can only be captured after the first device run (`docs/DEVICE_TEST_MATRIX.md`).

## Before submitting

- [ ] Replace the developer name, contact email and policy URL placeholders.
- [ ] Host the privacy policy at a public HTTPS address.
- [ ] Keep the helper's own operator details accurate in the policy.
- [ ] Add at least one licensed `.glb` character; an empty catalog cannot recognise anything.
- [ ] Build with the upload key and upload the `.aab`, not an APK.
- [ ] Confirm Play App Signing is enrolled and the upload certificate is backed up.
- [ ] Complete the Data safety form from the table above, not from memory.
