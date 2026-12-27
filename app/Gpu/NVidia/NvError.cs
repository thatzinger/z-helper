namespace GHelper.Gpu.NVidia
{
    // Without an NVIDIA card, asking one of its errors for its text is an error itself
    public static class NvError
    {
        public static string Text(Exception ex)
        {
            try { return ex.Message; }
            catch { return ex.GetType().Name; }
        }
    }
}
