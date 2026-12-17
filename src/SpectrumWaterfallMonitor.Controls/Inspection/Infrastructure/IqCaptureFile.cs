using System;
using System.IO;
using System.Numerics;

namespace SpectrumWaterfallMonitor.Controls.Inspection.Infrastructure
{
    internal static class IqCaptureFile
    {
        private const uint Magic = 0x50435149; // IQCP
        private const int Version = 1;
        private const int HeaderSize = 72;
        private const int BytesPerSample = 16;

        public static void Save(string path, IqCapture capture)
        {
            Validate(capture.RowIndex, capture.CenterMhz, capture.SpanMhz, capture.Decimation,
                capture.AnalysisCenterMhz, capture.Samples.Length, capture.Format);
            var destination = Path.GetFullPath(path);
            var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".iqcap-{Guid.NewGuid():N}.tmp");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new BinaryWriter(stream))
                {
                    writer.Write(Magic);
                    writer.Write(Version);
                    writer.Write((double)capture.Format.SampleRateHz);
                    writer.Write(capture.Format.CenterMhz);
                    writer.Write(IqInspectionSession.CapturePreRoll);
                    writer.Write(capture.RowIndex);
                    writer.Write(capture.CenterMhz);
                    writer.Write(capture.SpanMhz);
                    writer.Write(capture.Decimation);
                    writer.Write(capture.AnalysisCenterMhz);
                    writer.Write(capture.Samples.Length);
                    writer.Write((int)IqInspectionSession.RowDuration.TotalMilliseconds);
                    foreach (var sample in capture.Samples.Span)
                    {
                        writer.Write(sample.Real);
                        writer.Write(sample.Imaginary);
                    }
                }

                File.Move(temporary, destination, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    File.Delete(temporary);
                }
            }
        }

        public static IqCapture Open(string path)
        {
            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);
            if (stream.Length < HeaderSize || reader.ReadUInt32() != Magic || reader.ReadInt32() != Version)
            {
                throw new InvalidDataException("This is not a supported I/Q capture.");
            }

            var rate = reader.ReadDouble();
            var inputCenter = reader.ReadDouble();
            if (!double.IsFinite(rate) || rate < 5120 || rate > 20_000_000 || rate != Math.Truncate(rate) ||
                reader.ReadInt32() != IqInspectionSession.CapturePreRoll)
            {
                throw new InvalidDataException("Unsupported I/Q capture sample format.");
            }

            var format = new IqStreamFormat((int)rate, inputCenter);
            var row = reader.ReadInt64();
            var center = reader.ReadDouble();
            var span = reader.ReadDouble();
            var decimation = reader.ReadInt32();
            var analysisCenter = reader.ReadDouble();
            var count = reader.ReadInt32();
            if (reader.ReadInt32() != IqInspectionSession.RowDuration.TotalMilliseconds)
            {
                throw new InvalidDataException("Unsupported I/Q capture row duration.");
            }

            Validate(row, center, span, decimation, analysisCenter, count, format);
            if (stream.Length != HeaderSize + (long)count * BytesPerSample)
            {
                throw new InvalidDataException("The capture length does not match its header.");
            }
            var samples = new Complex[count];
            for (var i = 0; i < samples.Length; i++)
            {
                var real = reader.ReadDouble();
                var imaginary = reader.ReadDouble();
                if (!double.IsFinite(real) || !double.IsFinite(imaginary))
                {
                    throw new InvalidDataException("The I/Q capture contains invalid sample values.");
                }
                samples[i] = new Complex(real, imaginary);
            }

            return new IqCapture
            {
                RowIndex = row,
                CenterMhz = center,
                SpanMhz = span,
                Decimation = decimation,
                AnalysisCenterMhz = analysisCenter,
                Samples = samples,
                Format = format
            };
        }

        private static void Validate(long row, double center, double span, int decimation, double analysisCenter, int count, IqStreamFormat format)
        {
            if (row < 0 || !double.IsFinite(center) ||
                Math.Abs(center - format.CenterMhz) > format.InspectionLimitMhz ||
                !double.IsFinite(span) || span < format.MinimumSpanMhz || span > format.MaximumSpanMhz ||
                decimation < 2 || decimation > IqInspectionSession.MaximumDecimation || !BitOperations.IsPow2(decimation) ||
                count != (IqInspectionSession.CapturePreRoll + format.SamplesPerRow))
            {
                throw new InvalidDataException("The I/Q capture settings are invalid.");
            }

            var outputRate = format.SampleRateHz / decimation;
            var marginHz = (format.SampleRateHz - outputRate) / 2;
            if (!double.IsFinite(analysisCenter) ||
                Math.Abs(analysisCenter - format.CenterMhz) * 1_000_000 >
                    marginHz + format.SampleRateHz * 1e-10)
            {
                throw new InvalidDataException("The recorded Zoom FFT center is outside the capture band.");
            }
        }
    }
}

