# Third-party notices

- `Cube.Pdf.Pdfium` 9.10.0 — PDFium .NET wrapper. Project repository: https://github.com/cube-soft/cube.pdf. The Cube.Pdf source is distributed under the license terms documented by that project (Apache 2.0 for the PDFium wrapper).
- `Cube.Native.Pdfium.Lite` 158.0.8127 — Windows x64 native PDFium runtime. Package information: https://www.nuget.org/packages/Cube.Native.Pdfium.Lite/158.0.8127 . The package maintainer identifies its package as an independently assembled, Lite PDFium build; its repository publishes a 3-Clause BSD license for the native package.
- `Microsoft.NET.Test.Sdk` 17.12.0, `MSTest.TestAdapter` 3.6.4 and `MSTest.TestFramework` 3.6.4 are used for tests only and are not included in the portable application output.

The workflow restores these pinned NuGet packages during CI. The application itself does not make network requests.
