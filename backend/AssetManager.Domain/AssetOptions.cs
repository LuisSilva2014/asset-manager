namespace AssetManager.Domain
{
    public static class AssetOptions
    {
        public static readonly string[] Categories = { "Display", "Network", "Compute", "Sensor" };

        public static readonly string[] Locations = { "Toronto", "Vancouver", "Montreal", "Calgary" };

        public static readonly string[] Statuses = { "Active", "Maintenance", "InActive" };

        public static bool Contains(string[] allowed, string value)
        {
            if (allowed == null || string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string candidate = value.Trim();
            for (int index = 0; index < allowed.Length; index++)
            {
                if (allowed[index] == candidate)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
