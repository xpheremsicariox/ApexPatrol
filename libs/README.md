# ApexPatrol build references
Only the project's own authorized ApexCommon.dll (1.6.0 or compatible newer API) may be stored here. Alternatively use ApexCommon installed in the GTA V root or set CommonPath.

Do not commit RagePluginHook.dll, LSPD First Response.dll or RAGENativeUI.dll, including to private branches. RAGE Plugin Hook and RAGENativeUI restore from pinned NuGet packages as compile-only dependencies. LSPDFR is referenced from your own GTA V installation (GTA5_DIR) or an explicit external LspdfrPath.

A manual GitHub-hosted build requires the repository secret LSPDFR_REFERENCE_URL pointing to an authorized private HTTPS source for the genuine LSPDFR compile DLL. It downloads outside the checkout into runner temporary storage. Do not use an unauthorized redistribution source. If no such source is available, build locally instead. No SDK DLL is included in ApexPatrol releases.

Use the shared scripts/Build-Package.ps1 script to compile and package on Windows. It checks assembly identities and ApexCommon file version before compilation. No ZIP is created on a failed build. The actual installed LSPDFR DLL is required; NuGet references alone do not provide it.
