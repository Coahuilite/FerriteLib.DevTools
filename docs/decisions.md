# Tools implementation decisions

## Adopted product boundary and 1.7 policy (2026-11-06)

Keep one repository with two independently buildable/installable deliverables: the offline workbench and the in-game developer tool. Share selection, observation, actions, document locations and transport contracts; keep virtual-stage hosting out of the in-game startup chain. Build/stage now select Offline or Game17; the original All route remains available.

Target RimWorld 1.7 and follow its current APIs/namespaces. Do not reject an otherwise compatible installation solely because a game build/revision/MVID differs from a frozen list. The bridge records the selected actual modules and rejects mixed loaded identities; required interfaces/resources and FL capabilities remain gates. Historical fixed-input evidence retains its original identity. [Specification](specification.md) and [virtual stage](VIRTUAL-STAGE.md) own these requirements.

## Virtual target versus desktop (2026-11-07)

Use the game's existing active RenderTexture path, original ImGui backend and CameraTextureBaker for the target. Compose that texture into the desktop with a separate Fit/1:1/pan mapping. The target uses the current ResolutionUtility/Prefs UI-scale rule in isolated runtime state; never call display-mode or Prefs save APIs. Restore desktop GUI/screen state without flipping the game's UI-scale cache every pass. Existing v1 viewport/backbuffer methods keep their meanings; stage methods are additive.

Clean export does not clear and reselect a node: doing so could acquire a replacement mount under the same key. The explicit shell-v1 build now scopes FL's SuppressSelectionOutline around the original clean draw; Tools-owned diagnostic overlay is independently restored through SetInstruments. Old page-only builds retain Unsupported for annotated clean export. The complete US window and its original sizing policy are author inputs, not Tools-owned chrome.

## Explicit shell capability (2026-11-07)

Select ToolsWindowShell=true / -WindowShell with the advertised FL09 carrier pair in an independent build root. Default Current09 page builds do not require shell support. This is a compile-time capability plus an exact interface-version gate, not a second-carrier fallback or automatic old-carrier negotiation. A non-null UiPreviewInstance.WindowShell selects one shell.Draw; the page-only branch remains unchanged. The shell/Host closes before its borrowed execution, and terminal failure notices retain their preview resources until shell close.

## Workflow before chrome

The primary content is the selected consumer and its current nodes. The secondary content is state, layout provenance and the last bounded result. Version and source details are tertiary. The primary action is **Read target**; sampling, outline, reload and export are explicit secondary actions. Closing a target retains that identity and shows Closed, rather than selecting another consumer.

Tools uses FerriteLib UiKit XML, its core widget registry and the injected theme tokens. It has no web framework, Tailwind, browser component library or independent dark-mode system. Containers use the UiKit spacing scale; typography and colors come from UiTheme. No separate renderer substitutes for the native adapter.

## Local agent transport

Topic → stdio JSON-RPC 2.0 or an HTTP/network service → choose local stdio plus explicit current-user named-pipe attach → no listening port, account, network service or additional package. JSON lines carry complete JSON-RPC envelopes. Protocol readers enqueue messages; the owner loop executes UI operations. Reads do not advance the page. Action request IDs are retained for result lookup before any retry.

## Product ownership

Topic → recreate a demo or build a reusable developer tool → choose one Tools workspace used by the game panel and headless entry → the workspace owns selection, bounded results and export; FerriteLib remains the sole authority for Host, Session, binding, action eligibility and target lifetime.

## Visual capability

The original implementation selected a fixed-build local bridge rather than an approximate renderer. The current direction retains the game's ImGui/font/editor chain in a separate Tools process while following 1.7 APIs under the policy above. The bridge is optional and does not enter FL or US. Actual incompatible interfaces/resources are Unsupported; a changed build number alone is not. No broad Bootstrap, game World/Map/Config/Saves, copied renderer or bundled game assets. Native capability is decided by actual render and interaction, independently of headless state evidence.


## Original-window cost and owner preparation

Use the released Host-owned optional preparation attachment; no Tools-side US method names, budget or hidden Capture mutation. The cost peer projects original window facts and queues an explicit finite request to its original sampler. It shares the semantic ledger/owner queue. Tools geometry sampling remains a different source and result. Human UI exposes an explicit pass value; the library has no default32 policy. Unknown metrics stay null.

## Real frame export

Reuse the game's existing post-backbuffer ScreenCaptureFeature and CameraTextureBaker, then existing PNG encoding. The bridge records the actual frame/Host/size/carrier beside the image. No draw replay, alternate renderer or OS capture workaround. Metadata reads public Session/Frame/Definition counters rather than performing an unnecessary rich UiHost.Observe. This is an implementation simplification, not a demonstrated rendering-bug fix: the earlier repeated-export pairs were byte-for-byte identical despite different image-viewing presentations. The former causal claim is withdrawn; inspect the actual PNG before attributing a viewer difference to the product. No page recreation, definition churn or cache disabling is used.
