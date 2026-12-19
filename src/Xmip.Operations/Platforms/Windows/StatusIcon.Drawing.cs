namespace Xmip.Operations;

internal static partial class StatusIcon
{
    private const int Size = 64;

    public static byte[] Draw(ReadOnlySpan<byte> mark, byte red, byte green, byte blue)
    {
        using MemoryStream data = new();
        using BinaryWriter writer = new(data);
        const int MaskSize = Size * Size / 8;
        const int BitmapSize = 40 + (Size * Size * 4) + MaskSize;
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)1);
        writer.Write((byte)Size);
        writer.Write((byte)Size);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(BitmapSize);
        writer.Write(22);
        writer.Write(40);
        writer.Write(Size);
        writer.Write(Size * 2);
        writer.Write((ushort)1);
        writer.Write((ushort)32);
        writer.Write(0);
        writer.Write(Size * Size * 4);
        writer.Write(new byte[16]);
        // A whole status light stays visible at tray size; the canonical X is white within it.
        const double Radius = 30;
        const double Center = 31.5;
        for (int y = Size - 1; y >= 0; y--)
        {
            for (int x = 0; x < Size; x++)
            {
                double distance = Math.Sqrt(Math.Pow(x - Center, 2) + Math.Pow(y - Center, 2));
                if (distance >= Radius)
                {
                    writer.Write(0);
                    continue;
                }

                int alpha = 0;
                if (x is >= 16 and < 48 && y is >= 16 and < 48)
                {
                    int sample = (((y - 16) * 2 * Size) + ((x - 16) * 2)) * 4;
                    alpha = mark[sample + 3];
                }
                writer.Write((byte)(blue + ((255 - blue) * alpha / 255)));
                writer.Write((byte)(green + ((255 - green) * alpha / 255)));
                writer.Write((byte)(red + ((255 - red) * alpha / 255)));
                writer.Write((byte)(255 * Math.Clamp(Radius - distance, 0, 1)));
            }
        }

        writer.Write(new byte[MaskSize]);
        return data.ToArray();
    }
}
