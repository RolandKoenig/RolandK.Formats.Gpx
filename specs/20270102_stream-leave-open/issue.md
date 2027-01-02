# Issue
`GpxFile.Save` / `GpxFile.SaveAsync` with the `Stream` overload close the given stream after writing.
The caller owns the stream and may still need it, for example to rewind a `MemoryStream` and read it again, or
to write more data to it.

The cause is the internal `StreamWriter`, which closes its underlying stream on dispose.
`GpxFile.Load` / `GpxFile.LoadAsync` with the `Stream` overload behave the same way because of the internal `StreamReader`.

## Requirements
 - The `Stream` overloads of `Save`, `SaveAsync`, `Load` and `LoadAsync` never close the given stream, also when saving
   or loading fails. The caller is responsible for disposing it
 - All data is written to the stream when `Save` returns / `SaveAsync` completes
 - The API follows .NET best practices. A breaking change is accepted for this
