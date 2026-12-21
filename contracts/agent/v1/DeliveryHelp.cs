namespace Shop.Agent.Contracts;

public sealed record DeliveryHelpRequest(string State, int Attempts, string ResponseClass)
{
    public bool IsValid() => Attempts > 0 &&
        State is "Sending" or "Retrying" or "Delivered" or "Failed" &&
        ResponseClass is "no_response" or "success" or "rate_limited" or "server_error" or "other";

    public string ExpectedGuidance() => State switch
    {
        "Delivered" => "delivery_confirmed",
        "Retrying" => "wait_for_retry",
        "Sending" => "await_result",
        "Failed" when Attempts >= 4 && ResponseClass is "no_response" or "rate_limited" or "server_error"
            => "retry_limit_reached",
        _ => "review_receiver"
    };
}

public sealed record DeliveryHelpReply(string Guidance, string Provider, string Model, int ModelTurns, int ToolCalls);
