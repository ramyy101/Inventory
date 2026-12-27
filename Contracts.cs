record Transfer(int Delta, string Reason);
record Input(string Name, int Quantity, string? Sku = null, int? ReorderPoint = null, int? CostCents = null, int? Version = null)
{
    public bool Valid => !string.IsNullOrWhiteSpace(Name) && Name.Length <= 120 && Quantity is >= 0 and <= 1000000 && (Sku == null || System.Text.RegularExpressions.Regex.IsMatch(Sku, @"\A[A-Za-z0-9_-]{1,32}\z")) && ReorderPoint is not (< 0 or > 1000000) && CostCents is not (< 0 or > 100000000);

    public void Update(Item i)
    {
        i.Name = Name.Trim();
        i.Quantity = Quantity;
        i.Sku = Sku?.ToUpperInvariant() ?? i.Sku;
        i.ReorderPoint = ReorderPoint ?? i.ReorderPoint;
        i.CostCents = CostCents ?? i.CostCents;
        i.Version++;
    }
}
