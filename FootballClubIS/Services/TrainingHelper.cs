namespace FootballClubIS.Services
{
    /// <summary>Maps DB training type/time_of_day strings to hex colors matching the design.</summary>
    public static class TrainingHelper
    {
        public static string TypeColor(string trainingType) => trainingType switch
        {
            "physical"      => "#8B0000",  // Силовая — тёмно-красный
            "tactical"      => "#FF8C00",  // Тактическая — оранжевый
            "technical"     => "#808080",  // Техническая — серый
            "match_practice"=> "#1A1A1A",  // Предматчевая — чёрный
            "recovery"      => "#2E7D32",  // Восстановительная — зелёный
            _               => "#999999"
        };

        public static string TimeColor(string timeOfDay) => timeOfDay switch
        {
            "evening"   => "#6A0DAD",  // Вечерняя — фиолетовый
            "afternoon" => "#00CED1",  // Обеденная — голубой
            "morning"   => "#FFD700",  // Утренняя — жёлтый
            _           => "#CCCCCC"
        };

        public static string TypeLabel(string trainingType) => trainingType switch
        {
            "physical"       => "Силовая",
            "tactical"       => "Тактическая",
            "technical"      => "Техническая",
            "match_practice" => "Предматчевая",
            "recovery"       => "Восстановительная",
            _                => trainingType
        };

        public static string TimeLabel(string timeOfDay) => timeOfDay switch
        {
            "evening"   => "Вечерняя",
            "afternoon" => "Обеденная",
            "morning"   => "Утренняя",
            _           => timeOfDay
        };
    }
}
