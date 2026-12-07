namespace Tomato.Application.Interfaces.ExternalServices;

public interface IPaymentClientFactory
{
    IPaymentClient GetClient(string method);
}
