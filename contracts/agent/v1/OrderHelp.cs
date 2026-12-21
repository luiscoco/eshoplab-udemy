namespace Shop.Agent.Contracts;

public sealed record OrderHelpRequest(string Status, string Topic)
{
    public bool IsValid() => (Topic is "status" or "next_step") &&
        Status is "Submitted" or "AwaitingValidation" or "StockConfirmed" or "Paid" or "Shipped" or "Cancelled";

    public string NextStep() => Status switch
    {
        "Paid" => "wait_for_dispatch",
        "Shipped" => "review_shipment",
        "Cancelled" => "review_cancellation",
        _ => "wait_for_update"
    };

    public bool Allows(string guidance) =>
        guidance == "review_timeline" || Topic == "next_step" && guidance == NextStep();
}

public sealed record OrderHelpReply(string Guidance, string Provider, string Model, int ModelTurns, int ToolCalls);
