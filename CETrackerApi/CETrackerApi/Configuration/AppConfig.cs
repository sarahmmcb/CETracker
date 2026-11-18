namespace CETrackerApi.Configuration;

public record AppConfig
{
    public string AuthApiBaseUrl { get; set; }
    public string AuthApiRegisterUserUrl { get; set; }
    public string AllowedHosts { get; set;  }
    public bool IsDocker { get; set; }
    public ConnectionStrings ConnectionStrings { get; set; }
}

public record ConnectionStrings
{
    public string Default { get; set; }
    public string Docker { get; set; }
}
