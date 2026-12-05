<!--
Working copy of the policy. Before publishing:
  1. Replace [DEVELOPER NAME], [DEVELOPER CONTACT EMAIL] and [PUBLIC POLICY URL].
  2. Set the effective date to the day it is first published.
  3. Host it at a public HTTPS address and use that exact address in Play Console.
  4. Confirm the operator of the drawing helper is named where the policy asks.
`Shaka Laka > Release > Validate Release Setup` refuses to build while the contact
or the policy URL is a placeholder. See docs/RELEASE.md.
-->

# Privacy policy - Shaka Laka Bhoom Bhoom

Effective date: 5 December 2026

This policy is published at [PUBLIC POLICY URL].

Shaka Laka Bhoom Bhoom is made by [DEVELOPER NAME]. Questions about privacy can be sent to
[DEVELOPER CONTACT EMAIL].

## The short version

The app has no accounts, no ads and no analytics. Drawings are saved on the phone. A drawing
leaves the phone only when a child taps **Use it**, so that a drawing helper can recognise it. The
camera is used only while a creature is being placed in the room.

## What the app uses, and why

### Drawings

Drawings are created and kept in the app's private storage on the phone. When the child taps
**Use it**, the drawing is sent over the network to the drawing-helper address configured in
Settings. The helper passes it to Google's Gemini API to identify the creature. The helper keeps
the drawing only in memory for that request and does not write it to disk. The helper records
request metadata - a request id, time, outcome, and the matched character id - but not the drawing
itself. An IP address is recorded only when a rate limit is hit, to stop abuse.

### Camera and augmented reality

The camera is requested only when the child chooses to put a creature in the room. Camera frames
are processed on the phone by Google ARCore to find surfaces; the app does not save photos or
videos and does not send camera images to the helper. On phones without ARCore the camera is
never needed for drawing, recognition or saving.

### Saved creations and settings

Saved creations (the drawing and the chosen friend's name) live in the app's private storage. The
drawing-helper address, text-size choice and motion choice are stored on the phone. Nothing is
uploaded except the drawing described above.

### What the app does not do

The app has no user accounts, no advertising, no analytics or crash reporting, and it does not
collect names, email addresses, location, contacts, microphone audio or advertising identifiers.
It does not sell or share personal information.

## Third parties

Google's Gemini API (Google LLC) processes the drawing for recognition. Google's handling of that
data is governed by Google's privacy policy and the terms of the API account used by the drawing
helper. If the helper is hosted by a school, club or other organisation, that organisation
operates it and is responsible for its logs. The app itself ships no third-party analytics or
advertising SDKs.

## Children's privacy

The app is designed for children and their grown-ups. It does not ask for a name, email address,
age or any other personal information. A grown-up sets the helper address; that address is not
personal information about the child. Because no account exists, there is no profile to access or
correct. A parent or guardian can delete a drawing inside **My creations**, or remove all app data
by uninstalling the app.

## Keeping and deleting data

Drawings on the phone stay until the child deletes them in **My creations** or uninstalls the app.
The helper keeps only short-lived request logs; ask the person who operates the helper how long
those logs are kept. To delete data held by the helper, contact the operator at the address that
appears in the app's Settings on the device.

## Security

Drawings are sent over the network to the configured helper. A release should use an HTTPS helper
address; a plain HTTP address is suitable only for a trusted local network during testing. No
method of transmission or storage is completely secure, but the app keeps the drawing on the
phone unless the child explicitly asks for recognition.

## Changes

If this policy changes, the effective date above changes and the new version is published at the
same address. Material changes will be described in the app's store listing.

## Contact

Questions about this policy: [DEVELOPER CONTACT EMAIL].
