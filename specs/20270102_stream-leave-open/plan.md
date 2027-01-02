# Plan
## API
The method signatures stay as they are, only the behavior changes: `GpxFile` no longer closes streams it did not open.

There is no `leaveOpen` parameter. In .NET, `leaveOpen` is common on types that wrap a stream and hold on to it
(`StreamWriter`, `ZipArchive`). Methods that only use a stream during the call leave it open without offering a parameter
(`XmlSerializer.Serialize`, `JsonSerializer.Serialize`, `XDocument.Save`). `GpxFile` belongs to the second group.
This also matches the existing `TextWriter` / `TextReader` overloads, which already leave the given object open.

## Breaking change
Callers relying on `GpxFile` to close the stream have to dispose it themselves:

```csharp
await using var stream = File.Create("MyFile.gpx");
await GpxFile.SaveAsync(gpxFile, stream);
```

The compiler does not report affected calls, so this has to be mentioned in the release notes.

## Steps
1. `src/RolandK.Formats.Gpx/GpxFile.cs`
   - Create the `StreamWriter` / `StreamReader` in the four `Stream` overloads with `leaveOpen: true`. Encoding defaults
     stay unchanged (UTF-8 without BOM for writing, encoding detection for reading)
   - Add XML docs to these overloads: the stream stays open and the caller disposes it. For `Load`, also state that the
     stream position after loading is undefined, because `StreamReader` reads ahead
   - The file path overloads stay unchanged, they open and close their own file
2. Tests in `src/RolandK.Formats.Gpx.Tests/FileLoad/GpxFileStreamHandlingTests.cs`, each for sync and async
   - Save: stream is still open, and can be rewound and loaded again with the same content
   - Load: stream is still open
   - Load of invalid content: throws, stream is still open
   - Save to a file path: file is closed afterwards and can be loaded again
3. `README.md`: add a short sample for saving to a stream, stating that the caller disposes it
4. Run build and all tests in Release configuration