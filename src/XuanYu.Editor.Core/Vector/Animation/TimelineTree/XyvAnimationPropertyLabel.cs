namespace XuanYu.Editor.Xyv;

public static class XyvAnimationPropertyLabel
{
    public static string Format(string property)
    {
        string? name = property switch
        {
            "translate" => "位移", "rotate" => "旋转", "scale" => "缩放", "transform" => "变换",
            "opacity" => "不透明度", "fill" => "填充颜色", "stroke" => "描边颜色",
            "fill-opacity" => "填充透明度", "stroke-opacity" => "描边透明度",
            "stroke-width" => "描边宽度", "stroke-dashoffset" => "描边偏移",
            "stop-color" => "渐变色", "stop-opacity" => "渐变透明度", "offset" => "渐变偏移",
            "x" => "位置 X", "y" => "位置 Y", "cx" => "中心 X", "cy" => "中心 Y",
            "r" => "半径", "rx" => "水平半径", "ry" => "垂直半径",
            "width" => "宽度", "height" => "高度",
            "x1" => "起点 X", "y1" => "起点 Y", "x2" => "终点 X", "y2" => "终点 Y",
            "d" => "路径数据", "motion" => "路径运动", "stdDeviation" => "模糊标准差",
            "visibility" => "可见性", _ => null
        };
        return name is null ? property : $"{property}：{name}";
    }
}