function New-GovFinding($Rule,$Path,[int]$Actual,[int]$Limit,$Impact,$Message) {
    [pscustomobject]@{
        Rule=$Rule
        Path=$Path
        Actual=$Actual
        Limit=$Limit
        Severity=[Math]::Max(1,$Actual-$Limit)
        ImpactPaths=@($Impact | Sort-Object -Unique)
        Message=$Message
    }
}

function Get-GovDirectoryFindings($Files,[string]$RepositoryRoot) {
    $dirs=@{}
    foreach ($file in $Files) {
        $relative=Get-GovRelativePath $file.Root $file.FullPath
        $depth=$relative.Split('/').Length-1
        if (!$depth -and $relative -notin $file.RootEntries) {
            New-GovFinding G001 $file.Path 1 0 @($file.Path) '根目录源码需核实工程必要性'
        }
        $path=$file.Path
        for ($i=$depth; $i -gt 0; $i--) {
            $child=$path
            $path=$path.Substring(0,$path.LastIndexOf('/'))
            if (!$dirs.ContainsKey($path)) {
                $dirs[$path]=@{Depth=$i; Direct=@(); Children=@{}; Descendants=@()}
            }
            $node=$dirs[$path]
            if ($i -eq $depth) { $node.Direct+=$file.Path }
            else {
                $node.Children[$child]=$true
                $node.Descendants+=$file.Path
            }
        }
    }
    foreach ($path in $dirs.Keys | Sort-Object) {
        $node=$dirs[$path]
        $n=$node.Direct.Count
        if ($node.Depth -eq 1) {
            if ($n) { New-GovFinding G002 $path $n 0 $node.Direct '一级分类目录有直接源码' }
            continue
        }
        if ($n -gt 5) { New-GovFinding G003 $path $n 5 $node.Direct '直接源码文件超限' }
        if ($node.Children.Count -gt 5) {
            New-GovFinding G004 $path $node.Children.Count 5 $node.Descendants '源码子目录超限'
        }
    }
}
