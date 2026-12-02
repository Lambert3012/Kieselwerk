public static class CellDump
{
    public static string Run()
    {
        var f = KW.Presentation.GameRoot.Instance.Session.Field;
        var sb = new System.Text.StringBuilder();
        for (int z = -6; z <= 33; z += 3)
        {
            sb.Append(z.ToString().PadLeft(3) + ": ");
            for (int x = -12; x <= 12; x += 4)
            {
                int q = f.CellAt(x, z);
                sb.Append((q < 0 ? "-" : f.Count(q).ToString()).PadLeft(5));
            }
            sb.Append("   h(0)=" + f.SampleHeight(0, z).ToString("0.00") + "\n");
        }
        return sb.ToString();
    }
}
