# Tools implementation decisions

## Workflow before chrome

The primary content is the selected consumer and its current nodes. The secondary content is state, layout provenance and the last bounded result. Version and source details are tertiary. The primary action is **Read target**; sampling, outline, reload and export are explicit secondary actions. Closing a target retains that identity and shows Closed, rather than selecting another consumer.

Tools uses FerriteLib UiKit XML, its core widget registry and the injected theme tokens. It has no web framework, Tailwind, browser component library or independent dark-mode system. Containers use the UiKit spacing scale; typography and colors come from UiTheme. No separate renderer substitutes for the native adapter.

## Local agent transport

Topic → stdio JSON-RPC 2.0 or an HTTP/network service → choose local stdio plus explicit current-user named-pipe attach → no listening port, account, network service or additional package. JSON lines carry complete JSON-RPC envelopes. Protocol readers enqueue messages; the owner loop executes UI operations. Reads do not advance the page. Action request IDs are retained for result lookup before any retry.

## Product ownership

Topic → recreate a demo or build a reusable developer tool → choose one Tools workspace used by the game panel and headless entry → the workspace owns selection, bounded results and export; FerriteLib remains the sole authority for Host, Session, binding, action eligibility and target lifetime.

## Visual capability

Topic → public-only host, fixed-build local bridge, or approximate renderer → adopt the fixed-build local bridge for exact 1.7.5000 rev1275 → use the existing game ImGui/font/editor chain in a separate Tools process. The bridge is optional and does not enter FL or US. A changed build/resources is Unsupported. No broad Bootstrap, game World/Map/Config/Saves, copied renderer or bundled game assets. Native capability is decided by actual render and interaction, independently of headless state evidence.


## p5 original-window cost and owner preparation

Use the released Host-owned optional preparation attachment; no Tools-side US method names, budget or hidden Capture mutation. The cost peer projects original window facts and queues an explicit finite request to its original sampler. It shares the semantic ledger/owner queue. Tools geometry sampling remains a different source and result. Human UI exposes an explicit pass value; the library has no default32 policy. Unknown metrics stay null.

## Real frame export

Reuse the game's existing post-backbuffer ScreenCaptureFeature and CameraTextureBaker, then existing PNG encoding. The bridge records the actual frame/Host/size/carrier beside the image. No draw replay, alternate renderer or OS capture workaround. Metadata reads public Session/Frame/Definition counters rather than performing an unnecessary rich UiHost.Observe. This is an implementation simplification, not a demonstrated rendering-bug fix: the earlier repeated-export pairs were byte-for-byte identical despite different image-viewing presentations. The former causal claim is withdrawn; inspect the actual PNG before attributing a viewer difference to the product. No page recreation, definition churn or cache disabling is used.

