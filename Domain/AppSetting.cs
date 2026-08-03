namespace Domain
{
    public class AppSetting
    {
        public ConnectionStrings ConnectionStrings { get; set; } = new();
        public Logging Logging { get; set; } = new();
        public SecretToken SecretToken { get; set; } = new();
        public string AllowedHosts { get; set; } = "*";
    }

    public class ConnectionStrings
    {
        public string DefaultConnection { get; set; } = string.Empty;
        public string LocalDockerConnection { get; set; } = string.Empty;
        public string DockerConnection { get; set; } = string.Empty;
    }

    public class Logging
    {
        public LogLevel LogLevel { get; set; } = new();
    }

    public class LogLevel
    {
        public string Default { get; set; } = "Information";
        public string MicrosoftAspNetCore { get; set; } = "Warning";
    }

    public class SecretToken
    {
        public string Value { get; set; } = string.Empty;
    }
}
