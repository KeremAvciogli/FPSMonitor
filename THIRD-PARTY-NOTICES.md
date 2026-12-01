# Third-party notices

## PresentMon
`Assets/PresentMon.exe` is the unmodified PresentMon 2.6.0 console application.
Source: https://github.com/GameTechDev/PresentMon (tag `v2.6.0`)
License: MIT. Full text from the project's `LICENSE.txt`:

```
Copyright (C) 2017-2024 Intel Corporation

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"),
to deal in the Software without restriction, including without limitation
the rights to use, copy, modify, merge, publish, distribute, sublicense,
and/or sell copies of the Software, and to permit persons to whom
the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included
in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS
OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.  IN NO EVENT SHALL
THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES
OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE,
ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE
OR OTHER DEALINGS IN THE SOFTWARE.
```

## LibreHardwareMonitor
LibreHardwareMonitorLib 0.9.6 (NuGet package) is used unmodified; FPSMonitor does not change its source code.
Source: https://github.com/LibreHardwareMonitor/LibreHardwareMonitor
License: Mozilla Public License 2.0 (MPL-2.0). Full text: https://www.mozilla.org/en-US/MPL/2.0/
The source code of this library is available at the link above under the terms of the MPL-2.0.

## PawnIO
PawnIO is not shipped inside FPSMonitor. The installer (or the "PawnIO'yu kur" button) installs it separately
with `winget install namazso.PawnIO`. FPSMonitor talks to it only through LibreHardwareMonitor.
Source: https://github.com/namazso/PawnIO
License: GNU General Public License, version 2 or (at your option) any later version, with a special exception
for independent modules that communicate with PawnIO only through its device IO control interface
(see the project's `README.md` and `COPYING`).
