# Concatenates public-site CSS/JS into wwwroot/bundles (fewer requests, no third-party CDNs).
# Runs automatically before build when a source file changes (see MyWebSite.csproj, target BundleAssets).
param([string]$WebRoot = (Join-Path $PSScriptRoot '..\wwwroot'))
$ErrorActionPreference = 'Stop'

$bundles = [ordered]@{
    'bundles/site-critical.css' = @(
        'vendor/fonts/fonts.css',
        'userThema/lib/owlcarousel/assets/owl.carousel.min.css',
        'userThema/css/bootstrap.min.css'
    )
    'bundles/site-deferred.css' = @(
        'vendor/fontawesome/css/all.min.css',
        'vendor/sweetalert2/sweetalert2.min.css',
        'userThema/lib/animate/animate.min.css'
    )
    'bundles/site.js' = @(
        'vendor/bootstrap-5.0.0/bootstrap.bundle.min.js',
        'lib/jquery/dist/jquery.min.js',
        'lib/jquery-validation/dist/jquery.validate.min.js',
        'lib/jquery-validation-unobtrusive/jquery.validate.unobtrusive.min.js',
        'userThema/lib/wow/wow.min.js',
        'userThema/lib/easing/easing.min.js',
        'userThema/lib/waypoints/waypoints.min.js',
        'userThema/lib/counterup/counterup.min.js',
        'userThema/lib/owlcarousel/owl.carousel.min.js',
        'vendor/sweetalert2/sweetalert2.min.js',
        'userThema/js/main.js'
    )
}

$utf8 = New-Object System.Text.UTF8Encoding($false)
foreach ($target in $bundles.Keys) {
    $isJs = $target.EndsWith('.js')
    $sb = New-Object System.Text.StringBuilder
    foreach ($src in $bundles[$target]) {
        $text = [IO.File]::ReadAllText((Join-Path $WebRoot $src)).TrimStart([char]0xFEFF)
        # Drop source map references (maps are not shipped) and per-file @charset (only valid at file start).
        $text = $text -replace '(?m)^\s*//# sourceMappingURL=.*$', '' -replace '/\*# sourceMappingURL=[^*]*\*/', '' -replace '@charset\s+"UTF-8";', ''
        [void]$sb.Append("/* $src */`n").Append($text)
        [void]$sb.Append($(if ($isJs) { "`n;`n" } else { "`n" }))
    }
    $out = Join-Path $WebRoot $target
    New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
    [IO.File]::WriteAllText($out, $sb.ToString(), $utf8)
}
