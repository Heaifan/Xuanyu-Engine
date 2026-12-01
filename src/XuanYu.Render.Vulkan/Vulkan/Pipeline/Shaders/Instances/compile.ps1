$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:VULKAN_SDK 'Bin/glslc.exe'
$validator = Join-Path $env:VULKAN_SDK 'Bin/spirv-val.exe'
if (!(Test-Path -LiteralPath $compiler) -or !(Test-Path -LiteralPath $validator)) {
    throw 'VULKAN_SDK 必须指向现有 Vulkan SDK。'
}
$source = Join-Path $PSScriptRoot 'billboard.vert'
& $compiler --target-env=vulkan1.3 -O $source -o "$source.spv"
if ($LASTEXITCODE -ne 0) { throw '实例 Shader 编译失败' }
& $validator --target-env vulkan1.3 "$source.spv"
if ($LASTEXITCODE -ne 0) { throw '实例 SPIR-V 验证失败' }