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

    private Dictionary<PaymentStatusEnum, List<PaymentStatusEnum>> _paymentStatusTransitions =
        new Dictionary<PaymentStatusEnum, List<PaymentStatusEnum>>
        {
            { PaymentStatusEnum.Created,  new List<PaymentStatusEnum> { PaymentStatusEnum.Pending } },
            { PaymentStatusEnum.Pending,  new List<PaymentStatusEnum> { PaymentStatusEnum.Completed, PaymentStatusEnum.Failed } },
            { PaymentStatusEnum.Completed, new List<PaymentStatusEnum> { PaymentStatusEnum.Reversed } },
            { PaymentStatusEnum.Failed,   new List<PaymentStatusEnum>() } 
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
        var nextPaymentStatus = PaymentStatusEnum.Pending;

        if (!IsValidPaymentStatusTransition(nextPaymentStatus))
        {
            throw new ArgumentException("Invalid payment status transition.");
        }
        OrderTrackingId = orderTrackingId;
        RedirectUrl = redirectUrl;
        PaymentStatus = PaymentStatusEnum.Pending;
        UpdatedAt = DateTime.UtcNow;
    }
    
    public void MarkCompleted(decimal amountPaid, string currencyCode )
    {
        var nextPaymentStatus = PaymentStatusEnum.Completed;
        if (!IsValidPaymentStatusTransition(nextPaymentStatus))
        {
            throw new ArgumentException("Invalid payment status transition.");
        }
        var now = DateTime.UtcNow;
        var moneyPaid = Money.Create(amountPaid, currencyCode);
        
        AmountPaid = moneyPaid;
        PaymentStatus = nextPaymentStatus;
        OrderStatusEnum = (moneyPaid == AmountBilled) ? 
            OrderStatusEnum.FullyPaid : 
            moneyPaid > AmountBilled ? OrderStatusEnum.OverPaid : OrderStatusEnum.PartiallyPaid ;
        PaidAt = now;
        UpdatedAt = now;
    }
    public void MarkFailed()
    {
        var nextPaymentStatus = PaymentStatusEnum.Failed;
        if (!IsValidPaymentStatusTransition(nextPaymentStatus))
        {
            throw new ArgumentException("Invalid payment status transition.");
        }
        PaymentStatus = nextPaymentStatus;
        OrderStatusEnum = OrderStatusEnum.NotPaid;
        UpdatedAt = DateTime.UtcNow;
    }
    private bool IsValidPaymentStatusTransition(PaymentStatusEnum nextPaymentStatus)
    {
        var allowedTransitions = _paymentStatusTransitions[nextPaymentStatus];
        
        return allowedTransitions.Contains(nextPaymentStatus);
    }
}