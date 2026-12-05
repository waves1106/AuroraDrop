# Public installer source review scope

The `codex/offline-tap-review` branch is an installer-source review branch based on the previously public rc.3 commit `8384bfc`. It preserves that application's source and adds the reviewed offline TAP installation/build scripts and audit evidence summaries. It does not replace main, a release tag, the local application branch or any release artifact.

The local complete candidate remains `1.0.2-rc.3.offline1`, installer source commit `544c9bf`, application commit `642c5bb`. Its frozen application payload uses HomePod-startup-reference as the default startup/arrival sound and the haruudu recording as the default completion sound. These are the application's selected defaults, not personal/custom sounds. Their redistribution review is a separate matter. The asset files and local audio-default commit are not uploaded through this installer-only review branch. The complete candidate's matching source is delivered locally; do not claim this review-only branch is that complete binary's source archive.

This installer-source review branch does not include the two default MP3 asset files, credentials, private logs, installers or runtime binaries. Built-in CC0 WAV assets already approved on the public base remain intact. TAP vendor binaries are obtained only as audited, pinned build inputs and are not committed here.

The GPL installer source is published for review. Its presence on GitHub is not a TAP redistribution clearance, clean-Windows installation result, iPhone acceptance or authorization for a formal release. See [the audit](AUDIT.md), [acceptance matrix](INSTALL-ACCEPTANCE.md) and [subsequent evidence](CONTINUATION.zh-CN.md).
