using Pesapal.Domain.Enums;
using Pesapal.Domain.ValueObjects;

public class PaymentOrder
{ 
    public Guid MerchantReferenceId { get; private set; }
    public Money AmountBilled { get; private set; }
    public Money? AmountPaid { get; private set; }
    public string? PaymentDescription { get; private set; }
    public string? OrderTrackingId { get; private set; }
    public string? RedirectUrl { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public PaymentStatusEnum PaymentStatus { get; private set; }
    public OrderStatusEnum OrderStatusEnum { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Dictionary<string, List<string>> _paymentStatusTransitions =
        new Dictionary<string, List<string>>
        {
            { "Created",  new List<string> { "Pending" } },
            { "Pending",  new List<string> { "Completed", "Failed" } },
            { "Completed", new List<string> { "Reversed" } },
            { "Failed",   new List<string>() } // empty list
        };
    private PaymentOrder(Guid merchantReferenceId, string currencyCode,decimal amountBilled, string paymentDescription)
    {
        MerchantReferenceId = merchantReferenceId;
        AmountBilled = Money.Create(amountBilled, currencyCode);
        PaymentDescription = paymentDescription;
        PaymentStatus = PaymentStatusEnum.Created;
        CreatedAt = DateTime.UtcNow;
    }

    public static PaymentOrder Create(string currencyCode, decimal amountBilled, string paymentDescription)
    {
        if (string.IsNullOrEmpty(paymentDescription))
        {
            throw new ArgumentException("Payment description cannot be null or empty.");
        }
        return new PaymentOrder(Guid.NewGuid(), currencyCode ,amountBilled, paymentDescription);
    }

    public  void MarkSubmitted(string orderTrackingId, string redirectUrl )
    {
        OrderTrackingId = orderTrackingId;
        RedirectUrl = redirectUrl;
        PaymentStatus = PaymentStatusEnum.Pending;
        UpdatedAt = DateTime.UtcNow;
    }
    
    public void MarkCompleted(decimal amountPaid, string currencyCode )
    {
        var now = DateTime.UtcNow;
        var moneyPaid = Money.Create(amountPaid, currencyCode);
        
        AmountPaid = moneyPaid;
        PaymentStatus = PaymentStatusEnum.Completed;
        OrderStatusEnum = (moneyPaid == AmountBilled) ? 
            OrderStatusEnum.FullyPaid : 
            moneyPaid > AmountBilled ? OrderStatusEnum.OverPaid : OrderStatusEnum.PartiallyPaid ;
        PaidAt = now;
        UpdatedAt = now;
    }
    public void MarkFailed()
    {
        PaymentStatus = PaymentStatusEnum.Failed;
        OrderStatusEnum = OrderStatusEnum.NotPaid;
        UpdatedAt = DateTime.UtcNow;
    }
}