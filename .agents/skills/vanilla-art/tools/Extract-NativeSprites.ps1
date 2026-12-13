<#
.SYNOPSIS
Extracts RimWorld 1.7 Waylith .dds.split textures (BC7/BC4) from Assets.zip into PNGs
and/or inspects PNG bounding boxes, alpha distribution, and mean body RGB values.
#>
param(
    [string]$RimWorldPath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld',
    [string]$OutDir = '',
    [string[]]$CoreEntries = @(),
    [string[]]$IdeologyEntries = @(),
    [string[]]$RoyaltyEntries = @(),
    [string[]]$BiotechEntries = @(),
    [string[]]$AnomalyEntries = @(),
    [string[]]$OdysseyEntries = @(),
    [string]$InspectDir = ''
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function Inspect-PngDir([string]$dir) {
    Get-ChildItem -LiteralPath $dir -Filter '*.png' | Sort-Object Name | ForEach-Object {
        $bmp = [System.Drawing.Bitmap]::FromFile($_.FullName)
        try {
            $w = $bmp.Width; $h = $bmp.Height
            $minX = $w; $minY = $h; $maxX = -1; $maxY = -1
            $opaque = 0; $dark = 0; $rSum = 0L; $gSum = 0L; $bSum = 0L
            for ($y = 0; $y -lt $h; $y++) {
                for ($x = 0; $x -lt $w; $x++) {
                    $p = $bmp.GetPixel($x, $y)
                    if ($p.A -le 10) { continue }
                    if ($x -lt $minX) { $minX = $x }; if ($y -lt $minY) { $minY = $y }
                    if ($x -gt $maxX) { $maxX = $x }; if ($y -gt $maxY) { $maxY = $y }
                    if ($p.A -eq 255) {
                        $opaque++
                        if ($p.R -lt 40 -and $p.G -lt 40 -and $p.B -lt 40) { $dark++ }
                        else { $rSum += $p.R; $gSum += $p.G; $bSum += $p.B }
                    }
                }
            }
            $n = [Math]::Max(1, $opaque - $dark)
            [pscustomobject]@{
                File     = $_.Name
                Width    = $w
                Height   = $h
                BBox     = "$minX,$minY..$maxX,$maxY"
                MeanBody = "$([int]($rSum/$n)),$([int]($gSum/$n)),$([int]($bSum/$n))"
            }
        } finally { $bmp.Dispose() }
    }
}

$hasExtract = $CoreEntries.Count -gt 0 -or $IdeologyEntries.Count -gt 0 -or $RoyaltyEntries.Count -gt 0 -or
              $BiotechEntries.Count -gt 0 -or $AnomalyEntries.Count -gt 0 -or $OdysseyEntries.Count -gt 0

if ($hasExtract) {
    if (-not $OutDir) { throw '-OutDir is required when extracting entries.' }
    New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
    $tmpWork = Join-Path $env:TEMP ('rim-extract-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
    $tmpExt = Join-Path $tmpWork 'extracted'
    $tmpDec = Join-Path $tmpWork 'decoder'
    New-Item -ItemType Directory -Force -Path $tmpExt, $tmpDec | Out-Null

    try {
        $zips = @(
            @{ Zip = (Join-Path $RimWorldPath 'Assets.zip'); Entries = $CoreEntries },
            @{ Zip = (Join-Path $RimWorldPath 'Data\Ideology\Assets.zip'); Entries = $IdeologyEntries },
            @{ Zip = (Join-Path $RimWorldPath 'Data\Royalty\Assets.zip'); Entries = $RoyaltyEntries },
            @{ Zip = (Join-Path $RimWorldPath 'Data\Biotech\Assets.zip'); Entries = $BiotechEntries },
            @{ Zip = (Join-Path $RimWorldPath 'Data\Anomaly\Assets.zip'); Entries = $AnomalyEntries },
            @{ Zip = (Join-Path $RimWorldPath 'Data\Odyssey\Assets.zip'); Entries = $OdysseyEntries }
        )
        Push-Location $tmpExt
        try {
            foreach ($z in $zips) {
                if ($z.Entries.Count -gt 0 -and (Test-Path -LiteralPath $z.Zip)) {
                    & tar -xf $z.Zip @($z.Entries)
                }
            }
        } finally { Pop-Location }

        # Build lightweight .NET 10 BC7/BC4 decoder referencing installed Waylith.dll + AssetRipper.TextureDecoder.dll
        $csproj = @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
</Project>
'@
        $progCs = @'
using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;

class Program {
    delegate int Decode(ReadOnlySpan<byte> input, int width, int height, Span<byte> output);
    delegate bool Join(ReadOnlySpan<byte> input, out byte[] output, out int length);
    static void Main(string[] args) {
        AssemblyLoadContext.Default.Resolving += (ctx, name) => {
            string p = Path.Combine(args[0], name.Name + ".dll");
            return File.Exists(p) ? ctx.LoadFromAssemblyPath(p) : null;
        };
        var waylith = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(args[0], "Waylith.dll"));
        var join = waylith.GetType("Waylith.Graphics.Textures.DdsFile", true)
            .GetMethod("TryJoin", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .CreateDelegate<Join>();
        var decoder = Assembly.LoadFrom(Path.Combine(args[0], "AssetRipper.TextureDecoder.dll"));
        var decode = decoder.GetType("AssetRipper.TextureDecoder.Bc.Bc7", true)
            .GetMethod("Decompress", [typeof(ReadOnlySpan<byte>), typeof(int), typeof(int), typeof(Span<byte>)])
            .CreateDelegate<Decode>();

        foreach (var path in Directory.EnumerateFiles(Path.Combine(args[1], "extracted"), "*.dds.split", SearchOption.AllDirectories)) {
            if (!join(File.ReadAllBytes(path), out var dds, out int length)) throw new InvalidDataException(path);
            int w = BinaryPrimitives.ReadInt32LittleEndian(dds.AsSpan(16));
            int h = BinaryPrimitives.ReadInt32LittleEndian(dds.AsSpan(12));
            int format = BinaryPrimitives.ReadInt32LittleEndian(dds.AsSpan(128));
            int blockSize = format == 98 ? 16 : (format == 80 ? 8 : throw new InvalidDataException($"{path} DXGI={format}"));
            int size = ((w + 3) / 4) * ((h + 3) / 4) * blockSize;
            if (!dds.AsSpan(0, 4).SequenceEqual("DDS "u8) || length < 148 + size) throw new InvalidDataException(path);
            byte[] rgba = new byte[w * h * 4];
            if (format == 80) DecodeBc4(dds.AsSpan(148, size), w, h, rgba);
            else {
                if (decode(dds.AsSpan(148, size), w, h, rgba) <= 0) throw new InvalidDataException(path);
                for (int i = 0; i < rgba.Length; i += 4) (rgba[i], rgba[i + 2]) = (rgba[i + 2], rgba[i]);
            }
            string stem = Path.GetFileName(path).Split('.')[0];
            WritePng(Path.Combine(args[2], stem + ".png"), rgba, w, h);
        }
    }
    static void DecodeBc4(ReadOnlySpan<byte> input, int w, int h, Span<byte> output) {
        Span<int> v = stackalloc int[8];
        for (int y = 0; y < h; y += 4) for (int x = 0; x < w; x += 4) {
            ulong block = BinaryPrimitives.ReadUInt64LittleEndian(input);
            input = input[8..];
            v[0] = (byte)block; v[1] = (byte)(block >> 8);
            bool full = v[0] > v[1]; int div = full ? 7 : 5;
            for (int s = 1; s < div; s++) v[s + 1] = ((div - s) * v[0] + s * v[1]) / div;
            if (!full) { v[6] = 0; v[7] = 255; }
            for (int iy = 0; iy < 4 && y + iy < h; iy++) for (int ix = 0; ix < 4 && x + ix < w; ix++) {
                int code = (int)((block >> (16 + 3 * (iy * 4 + ix))) & 7);
                int off = ((y + iy) * w + x + ix) * 4;
                output[off] = output[off + 1] = output[off + 2] = (byte)v[code]; output[off + 3] = 255;
            }
        }
    }
    static void WritePng(string path, byte[] rgba, int w, int h) {
        using var png = File.Create(path);
        png.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        var hdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(hdr, w);
        BinaryPrimitives.WriteInt32BigEndian(hdr.AsSpan(4), h);
        hdr[8] = 8; hdr[9] = 6;
        Chunk(png, "IHDR", hdr);
        using var buf = new MemoryStream();
        using (var zip = new ZLibStream(buf, CompressionLevel.Optimal, leaveOpen: true)) {
            for (int y = 0; y < h; y++) { zip.WriteByte(0); zip.Write(rgba, y * w * 4, w * 4); }
        }
        Chunk(png, "IDAT", buf.ToArray()); Chunk(png, "IEND", []);
    }
    static void Chunk(Stream o, string tag, byte[] data) {
        Span<byte> intBuf = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(intBuf, data.Length); o.Write(intBuf);
        var t = Encoding.ASCII.GetBytes(tag); o.Write(t); o.Write(data);
        uint crc = uint.MaxValue;
        foreach (var part in new[] { t, data }) foreach (byte b in part) {
            crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) == 0 ? crc >> 1 : (crc >> 1) ^ 0xedb88320u;
        }
        BinaryPrimitives.WriteUInt32BigEndian(intBuf, ~crc); o.Write(intBuf);
    }
}
'@
        Set-Content -LiteralPath (Join-Path $tmpDec 'Dec.csproj') -Value $csproj -Encoding UTF8
        Set-Content -LiteralPath (Join-Path $tmpDec 'Program.cs') -Value $progCs -Encoding UTF8
        & dotnet run --project (Join-Path $tmpDec 'Dec.csproj') -- $RimWorldPath $tmpWork $OutDir | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Decoder exited with $LASTEXITCODE" }
        Inspect-PngDir $OutDir | Format-Table -AutoSize
    } finally {
        Remove-Item -Recurse -Force $tmpWork -ErrorAction SilentlyContinue
    }
}

if ($InspectDir) {
    Inspect-PngDir $InspectDir | Format-Table -AutoSize
}
