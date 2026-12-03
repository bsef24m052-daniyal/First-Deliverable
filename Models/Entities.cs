namespace Fundwise.Models;



/// <summary>Main account. Balance is the total (real) money.</summary>


/// <summary>Budget carved out of the main account. Balance is what is left and can go negative (overspent).</summary>
public class Card
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public int? MiniAccountId { get; set; }
    public string CardNumber { get; set; } = string.Empty;
    public string HolderName { get; set; } = string.Empty;
    public string Expiry { get; set; } = string.Empty;
    public string Cvv { get; set; } = string.Empty;
    public bool IsFrozen { get; set; }

    public string FormattedNumber => string.Join(" ", Enumerable.Range(0, 4).Select(i => CardNumber.Substring(i * 4, 4)));
    public string MaskedNumber => "\u2022\u2022\u2022\u2022 \u2022\u2022\u2022\u2022 \u2022\u2022\u2022\u2022 " + CardNumber[^4..];
}
