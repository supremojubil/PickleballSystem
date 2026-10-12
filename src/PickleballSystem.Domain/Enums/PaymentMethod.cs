namespace PickleballSystem.Domain.Enums;

public enum PaymentMethod {
    Cash,
    GCash,
    Maya,
    BankTransfer,
    Card,

    /// <summary>Reserved for the online payment gateway integration (Phase 3).</summary>
    OnlineGateway
}
