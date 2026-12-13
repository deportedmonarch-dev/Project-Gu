$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, WindowsBase, System.Drawing

$sourceDir = $PSScriptRoot
$workDir = Split-Path -Parent $sourceDir
$mastersDir = Join-Path $sourceDir 'masters'
$exportDir = Join-Path $workDir 'export'
New-Item -ItemType Directory -Force -Path $exportDir | Out-Null

$brushes = @{}
function Read-Brush([string]$color) {
    if ([string]::IsNullOrWhiteSpace($color) -or $color -eq 'none') { return $null }
    if ($color -match '^url\(#(.+)\)$') { return $brushes[$Matches[1]] }
    [Windows.Media.SolidColorBrush]::new([Windows.Media.ColorConverter]::ConvertFromString($color))
}

function Parse-Points([string]$pts) {
    $tokens = ($pts.Trim() -replace ',', ' ') -split '\s+'
    $col = [Windows.Media.PointCollection]::new()
    for ($i = 0; $i + 1 -lt $tokens.Count; $i += 2) {
        $col.Add([Windows.Point]::new([double]$tokens[$i], [double]$tokens[$i + 1]))
    }
    return $col
}

function Build-Geometry($node) {
    switch ($node.LocalName) {
        'path' { return [Windows.Media.Geometry]::Parse($node.d) }
        'rect' {
            $x = if ($node.HasAttribute('x')) { [double]$node.x } else { 0.0 }
            $y = if ($node.HasAttribute('y')) { [double]$node.y } else { 0.0 }
            $w = [double]$node.width
            $h = [double]$node.height
            $rx = if ($node.HasAttribute('rx')) { [double]$node.rx } else { 0.0 }
            $ry = if ($node.HasAttribute('ry')) { [double]$node.ry } else { $rx }
            return [Windows.Media.RectangleGeometry]::new([Windows.Rect]::new($x, $y, $w, $h), $rx, $ry)
        }
        'ellipse' {
            $cx = [double]$node.cx; $cy = [double]$node.cy
            $rx = [double]$node.rx; $ry = [double]$node.ry
            return [Windows.Media.EllipseGeometry]::new([Windows.Point]::new($cx, $cy), $rx, $ry)
        }
        'circle' {
            $cx = [double]$node.cx; $cy = [double]$node.cy; $r = [double]$node.r
            return [Windows.Media.EllipseGeometry]::new([Windows.Point]::new($cx, $cy), $r, $r)
        }
        'line' {
            $p1 = [Windows.Point]::new([double]$node.x1, [double]$node.y1)
            $p2 = [Windows.Point]::new([double]$node.x2, [double]$node.y2)
            return [Windows.Media.LineGeometry]::new($p1, $p2)
        }
        'polygon' {
            $tokens = ($node.points.Trim() -replace ',', ' ') -split '\s+'
            $d = "M $($tokens[0]),$($tokens[1])"
            for ($i = 2; $i + 1 -lt $tokens.Count; $i += 2) { $d += " L $($tokens[$i]),$($tokens[$i+1])" }
            return [Windows.Media.Geometry]::Parse($d + ' Z')
        }
        'polyline' {
            $tokens = ($node.points.Trim() -replace ',', ' ') -split '\s+'
            $d = "M $($tokens[0]),$($tokens[1])"
            for ($i = 2; $i + 1 -lt $tokens.Count; $i += 2) { $d += " L $($tokens[$i]),$($tokens[$i+1])" }
            return [Windows.Media.Geometry]::Parse($d)
        }
        default { return $null }
    }
}

function Draw-Shapes($drawing, $nodes) {
    foreach ($node in $nodes) {
        if ($node.NodeType -ne 'Element') { continue }
        if ($node.LocalName -in @('defs', 'title', 'desc', 'metadata')) { continue }
        $hasOp = $node.HasAttribute('opacity')
        if ($hasOp) { $drawing.PushOpacity([double]$node.opacity) }
        if ($node.LocalName -eq 'g') {
            $pushedTx = $false
            if ($node.HasAttribute('transform')) {
                $tx = $node.transform.Trim()
                if ($tx -match '^matrix\((.+)\)$') {
                    $m = [Windows.Media.Matrix]::Parse($Matches[1])
                    $drawing.PushTransform([Windows.Media.MatrixTransform]::new($m))
                    $pushedTx = $true
                } elseif ($tx -match '^translate\(([^,\s]+)[,\s]+([^)]+)\)$') {
                    $drawing.PushTransform([Windows.Media.TranslateTransform]::new([double]$Matches[1], [double]$Matches[2]))
                    $pushedTx = $true
                }
            }
            Draw-Shapes $drawing $node.ChildNodes
            if ($pushedTx) { $drawing.Pop() }
            if ($hasOp) { $drawing.Pop() }
            continue
        }
        $geom = Build-Geometry $node
        if ($null -ne $geom) {
            $fillAttr = if ($node.HasAttribute('fill')) { $node.fill } else { 'none' }
            $fill = Read-Brush $fillAttr
            $pen = $null
            if ($node.HasAttribute('stroke') -and $node.stroke -ne 'none') {
                $sw = if ($node.HasAttribute('stroke-width')) { [double]$node.'stroke-width' } else { 1.0 }
                $pen = [Windows.Media.Pen]::new((Read-Brush $node.stroke), $sw)
                $pen.LineJoin = [Windows.Media.PenLineJoin]::Round
                $pen.StartLineCap = [Windows.Media.PenLineCap]::Round
                $pen.EndLineCap = [Windows.Media.PenLineCap]::Round
            }
            $drawing.DrawGeometry($fill, $pen, $geom)
        }
        if ($hasOp) { $drawing.Pop() }
    }
}

$expectedDims = @{
    'SmallStorageBowlA' = @(128, 128)
    'SmallStorageBowlB' = @(128, 128)
    'LargeStorageBowlA' = @(256, 256)
    'LargeStorageBowlB' = @(256, 256)
    'FeedingAltarA'     = @(128, 128)
    'FeedingAltarB'     = @(128, 128)
}

$files = Get-ChildItem -LiteralPath $mastersDir -Filter '*.svg' | Sort-Object Name
$manifest = foreach ($file in $files) {
    [xml]$data = Get-Content -LiteralPath $file.FullName -Raw
    $brushes.Clear()
    if ($data.svg.defs) {
        foreach ($grad in $data.svg.defs.ChildNodes) {
            if ($grad.NodeType -ne 'Element') { continue }
            if ($grad.LocalName -eq 'linearGradient') {
                $brush = [Windows.Media.LinearGradientBrush]::new()
                $brush.StartPoint = [Windows.Point]::new([double]$grad.x1, [double]$grad.y1)
                $brush.EndPoint = [Windows.Point]::new([double]$grad.x2, [double]$grad.y2)
            } elseif ($grad.LocalName -eq 'radialGradient') {
                $brush = [Windows.Media.RadialGradientBrush]::new()
                $brush.Center = [Windows.Point]::new([double]$grad.cx, [double]$grad.cy)
                $brush.GradientOrigin = $brush.Center
                $brush.RadiusX = $brush.RadiusY = [double]$grad.r
            } else { continue }
            $brush.MappingMode = [Windows.Media.BrushMappingMode]::Absolute
            foreach ($stop in $grad.ChildNodes) {
                if ($stop.NodeType -ne 'Element' -or $stop.LocalName -ne 'stop') { continue }
                $c = [Windows.Media.ColorConverter]::ConvertFromString($stop.'stop-color')
                if ($stop.HasAttribute('stop-opacity')) {
                    $c.A = [byte][Math]::Round(255 * [double]$stop.'stop-opacity')
                }
                $brush.GradientStops.Add([Windows.Media.GradientStop]::new($c, [double]$stop.offset))
            }
            $brushes[$grad.id] = $brush
        }
    }

    $w = [int]$data.svg.width
    $h = [int]$data.svg.height
    $visual = [Windows.Media.DrawingVisual]::new()
    $drawing = $visual.RenderOpen()
    Draw-Shapes $drawing $data.svg.ChildNodes
    $drawing.Close()

    $rtb = [Windows.Media.Imaging.RenderTargetBitmap]::new($w, $h, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
    $rtb.Render($visual)
    $enc = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($rtb))

    $dest = Join-Path $exportDir ($file.BaseName + '.png')
    $fs = [IO.File]::Create($dest)
    try { $enc.Save($fs) } finally { $fs.Dispose() }

    $bmp = [System.Drawing.Bitmap]::new($dest)
    try {
        $exp = $expectedDims[$file.BaseName]
        if ($null -ne $exp -and ($bmp.Width -ne $exp[0] -or $bmp.Height -ne $exp[1])) {
            throw "Unexpected dimensions $($bmp.Width)x$($bmp.Height) for $dest"
        }
        $alpha = @(0, 0, 0)
        $left = $w; $top = $h; $right = -1; $bottom = -1
        for ($y = 0; $y -lt $h; $y++) {
            for ($x = 0; $x -lt $w; $x++) {
                $a = $bmp.GetPixel($x, $y).A
                if ($a -eq 0) { $alpha[0]++; continue }
                if ($a -eq 255) { $alpha[2]++ } else { $alpha[1]++ }
                if ($x -lt $left) { $left = $x }
                if ($y -lt $top) { $top = $y }
                if ($x -gt $right) { $right = $x }
                if ($y -gt $bottom) { $bottom = $y }
            }
        }
        if ($alpha[0] -eq 0 -or $alpha[2] -eq 0 -or $left -lt 2 -or $top -lt 2 -or $right -ge ($w - 2) -or $bottom -ge ($h - 2)) {
            throw "Alpha or margin check failed for ${dest}: bounds=($left,$top..$right,$bottom) alpha=$($alpha -join ',')"
        }
        [pscustomobject]@{
            Asset = $file.BaseName
            File = "export/$($file.BaseName).png"
            Width = $w
            Height = $h
            AlphaBounds = "$left,$top..$right,$bottom"
            Transparent = $alpha[0]
            Translucent = $alpha[1]
            Opaque = $alpha[2]
            SHA256 = (Get-FileHash -LiteralPath $dest).Hash
        }
    } finally { $bmp.Dispose() }
}

$manifest | Export-Csv -NoTypeInformation -Encoding UTF8 -LiteralPath (Join-Path $exportDir 'export-manifest.csv')
$manifest | Format-Table Asset, Width, Height, AlphaBounds, Translucent, Opaque -AutoSize
