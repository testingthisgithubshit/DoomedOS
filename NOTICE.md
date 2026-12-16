# Attribution and distribution

DoomedOS is based on [ntdevlabs/tiny11builder](https://github.com/ntdevlabs/tiny11builder)
(the WinUI rewrite and its history are kept in this repository). The upstream
PowerShell builders were removed from this tree because they delete Defender and
WebView2; they remain in the upstream history.
The [S9 WoA installer](https://github.com/ntdevlabs/exynos9810-woa) was a design
reference; its source is not bundled with this application.

This upstream checkout contains no standalone license file. No new license
has been assigned to the upstream material by this rewrite. Confirm permission
and choose an appropriate license for your own contributions before public
redistribution; a public GitHub repository alone does not grant redistribution
rights.

Release packages include the .NET and Windows App SDK runtime dependencies.
Their license texts, third-party notices, or NuGet license metadata are included
under `extras\licenses`.
Windows installation media and ADK executables are not bundled. Windows
downloads, use and activation remain subject to Microsoft's terms.
