# Third-party notices

WinDivert 2.2 x64 by Basil Projects is distributed separately under its own terms. See [the included GNU LGPL v3 and GPL v3 text](LICENSE-windivert.txt), [upstream source and build instructions](https://github.com/basil00/WinDivert) and [published releases](https://github.com/basil00/WinDivert/releases).

## WinDivert x64 provenance

The immediate source is the local [GoodbyeDPI-Turkey 0.2.3rc3 distribution](https://github.com/cagritaskn/GoodbyeDPI-Turkey/releases/tag/release-0.2.3rc3-turkey), archived as "goodbyedpi-0.2.3rc3-turkey.zip". Its SHA-256 is B1F93B2E9434D93C5321275C4A3D0A87F3B822C552ECEABDBEB1610C879E1863. The two binaries below match the archive entries under x86_64/ byte for byte. LICENSE-windivert.txt also matches licenses/LICENSE-windivert.txt in that archive. The GoodbyeDPI executable is not included.

The maintainer's comparison with [official WinDivert builds](https://github.com/basil00/WinDivert/releases) found the unsigned DLL identical to the 2.2.0-A x64 DLL. The bundled driver differs from the 2.2.0-A, 2.2.0-B, 2.2.0-C and 2.2.2-A x64 drivers.

Windows reported a valid Authenticode signature from Cloudveil Technology Inc. for WinDivert64.sys during packaging. The signing certificate thumbprint is CCB01F0924E5250FE5E7E11857E1C51F97254D56. The file reports version 2.2. Its exact source commit and build configuration remain unknown. The upstream repository link identifies the project and does not establish a source match for this driver.

| File | SHA-256 |
| --- | --- |
| WinDivert.dll | 6110BFA44667405179C3E15E12AF1B62037E447ED59B054B19042032995E6C7E |
| WinDivert64.sys | E69B5BA3F0CD6CFB2983E442636E7F0B342B61B15264B0328317D4559C82CF50 |

The MIT license applies to the original vibeport code. Windows, .NET Framework and curl are supplied by the operating system.