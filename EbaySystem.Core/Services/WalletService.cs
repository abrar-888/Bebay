using EbaySystem.Core.Data;

namespace EbaySystem.Core.Services;

public class WalletService
{
    private readonly UserRepository _userRepository;

    public WalletService(UserRepository? userRepository = null)
    {
        _userRepository = userRepository ?? new UserRepository();
    }

    public async Task<(bool Success, string Message, decimal NewBalance)> AddFundsAsync(int userId, decimal amount)
    {
        if (amount <= 0)
            return (false, "Deposit amount must be greater than $0.00.", 0m);

        if (amount > 50000)
            return (false, "Maximum single deposit is $50,000.00.", 0m);

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null || !user.IsActive)
            return (false, "User account not found or inactive.", 0m);

        bool added = await _userRepository.AddBalanceAsync(userId, amount);
        if (added)
        {
            var updated = await _userRepository.GetByIdAsync(userId);
            decimal newBal = updated?.Balance ?? (user.Balance + amount);
            return (true, $"Successfully added ${amount:N2} to your wallet! Current balance: ${newBal:N2}", newBal);
        }

        return (false, "Failed to update balance.", user.Balance);
    }
}
