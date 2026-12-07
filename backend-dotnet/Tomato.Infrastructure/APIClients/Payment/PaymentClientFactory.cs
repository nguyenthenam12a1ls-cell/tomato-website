using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Tomato.Application.Interfaces.ExternalServices;
using Tomato.Domain.Constants;
using Tomato.Domain.Exceptions;

namespace Tomato.Infrastructure.APIClients.Payment;

public sealed class PaymentClientFactory : IPaymentClientFactory
{
    private readonly Dictionary<string, IPaymentClient> _clients;

    public PaymentClientFactory(IEnumerable<IPaymentClient> clients)
    {
        _clients = clients.ToDictionary(c => c.MethodName.ToLowerInvariant(), c => c);
    }

    public IPaymentClient GetClient(string method)
    {
        if (string.IsNullOrWhiteSpace(method))
        {
            throw new BusinessRuleException("Phương thức thanh toán là bắt buộc");
        }

        if (_clients.TryGetValue(method.Trim().ToLowerInvariant(), out var client))
        {
            return client;
        }

        throw new BusinessRuleException($"Phương thức thanh toán '{method}' không được hỗ trợ");
    }
}
