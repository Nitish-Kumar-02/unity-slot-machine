# Animations

Reel motion is primarily **code-driven** (`ReelController`): an ease-out-quart
slide of the symbol strip plus a sine settle bounce. Code-driven easing was
chosen over a fixed AnimationClip because spin duration differs per reel
(staggered stops) and the strip length depends on duration - a clip would
need runtime retiming for every spin.

`ReelSpin.anim` is included as a reference clip documenting the easing
profile (normalised 0 -> 1 over the base 1.6s spin) for designers who want
to preview or adapt the curve in the Animation window. The win popup uses a
code-driven ease-out-back pop (`WinPopupController`) for the same reason.
