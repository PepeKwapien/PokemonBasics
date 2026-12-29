using System;
using System.IO;
using System.Text;
using Serilog.Sinks.File;

namespace PokemonBasics.Tests.TestHelpers
{
    // Runs an action before every write to the log file, for example to make the disk slow
    public class SlowFileHooks : FileLifecycleHooks
    {
        private readonly Action _beforeWrite;

        public SlowFileHooks(Action beforeWrite)
        {
            _beforeWrite = beforeWrite;
        }

        public override Stream OnFileOpened(Stream underlyingStream, Encoding encoding)
        {
            return new SlowStream(underlyingStream, _beforeWrite);
        }

        private class SlowStream : Stream
        {
            private readonly Stream _stream;
            private readonly Action _beforeWrite;

            public SlowStream(Stream stream, Action beforeWrite)
            {
                _stream = stream;
                _beforeWrite = beforeWrite;
            }

            public override bool CanRead => false;
            public override bool CanSeek => _stream.CanSeek;
            public override bool CanWrite => true;
            public override long Length => _stream.Length;
            public override long Position { get => _stream.Position; set => _stream.Position = value; }

            public override void Write(byte[] buffer, int offset, int count)
            {
                _beforeWrite();
                _stream.Write(buffer, offset, count);
            }

            public override void Flush() => _stream.Flush();
            public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override long Seek(long offset, SeekOrigin origin) => _stream.Seek(offset, origin);
            public override void SetLength(long value) => _stream.SetLength(value);

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _stream.Dispose();
                }

                base.Dispose(disposing);
            }
        }
    }
}
