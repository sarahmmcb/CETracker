namespace CETrackerApi.Configuration;

public record JwtConfig
{
    public IEnumerable<string> ValidAudiences { get; set; }
    public string ValidIssuer { get; set; }
    public string Secret { get; set; }
}
