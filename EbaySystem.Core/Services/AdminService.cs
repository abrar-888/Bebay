using EbaySystem.Core.Data;
using EbaySystem.Core.Models;
using Microsoft.Data.SqlClient;

namespace EbaySystem.Core.Services;

public class AdminService
{
    private readonly UserRepository _userRepository;
    private readonly ListingRepository _listingRepository;
    private readonly OrderRepository _orderRepository;
    public AdminService(
        UserRepository? userRepository = null,
        ListingRepository? listingRepository = null,
        OrderRepository? orderRepository = null)
    {
        _userRepository = userRepository ?? new UserRepository();
        _listingRepository = listingRepository ?? new ListingRepository();
        _orderRepository = orderRepository ?? new OrderRepository();
    }

    public async Task<List<User>> GetAllUsersAsync()
    {
        return await _userRepository.GetAllAsync();
    }

    public async Task<(bool Success, string Message)> ToggleUserActiveStatusAsync(int adminUserId, int targetUserId, bool isActive)
    {
        if (adminUserId == targetUserId)
            return (false, "Administrators cannot deactivate their own account.");

        var target = await _userRepository.GetByIdAsync(targetUserId);
        if (target == null)
            return (false, "Target user not found.");

        bool updated = await _userRepository.UpdateActiveStatusAsync(targetUserId, isActive);
        if (updated)
        {
            string state = isActive ? "activated" : "deactivated";
            return (true, $"User '{target.Username}' has been successfully {state}.");
        }

        return (false, "Failed to update user status.");
    }

    public async Task<(bool Success, string Message)> ChangeUserRoleAsync(int adminUserId, int targetUserId, UserRole newRole)
    {
        if (adminUserId == targetUserId)
            return (false, "Administrators cannot alter their own role.");

        var target = await _userRepository.GetByIdAsync(targetUserId);
        if (target == null)
            return (false, "Target user not found.");

        bool updated = await _userRepository.UpdateRoleAsync(targetUserId, newRole);
        if (updated)
        {
            return (true, $"User '{target.Username}' role updated to {newRole}.");
        }

        return (false, "Failed to update user role.");
    }

    public async Task<(bool Success, string Message)> DeleteUserAsync(int adminUserId, int targetUserId)
    {
        if (adminUserId == targetUserId)
            return (false, "Administrators cannot delete their own account.");

        var target = await _userRepository.GetByIdAsync(targetUserId);
        if (target == null)
            return (false, "Target user not found.");

        try
        {
            bool deleted = await _userRepository.DeleteAsync(targetUserId);
            if (deleted)
                return (true, $"User '{target.Username}' was successfully deleted.");
            return (false, "User could not be deleted.");
        }
        catch (SqlException ex)
        {
            return (false, $"Cannot delete user because related records exist. Try deactivating them instead. ({ex.Message})");
        }
    }

    public async Task<List<Listing>> GetAllListingsAsync()
    {
        return await _listingRepository.GetAllAsync();
    }

    public async Task<(bool Success, string Message)> RemoveListingAsync(int adminUserId, int listingId)
    {
        var listing = await _listingRepository.GetByIdAsync(listingId);
        if (listing == null)
            return (false, "Listing not found.");

        bool cancelled = await _listingRepository.UpdateStatusAsync(listingId, ListingStatus.Cancelled);
        if (cancelled)
        {
            return (true, $"Listing #{listingId} ('{listing.Title}') has been removed by administrator.");
        }

        return (false, "Failed to remove listing.");
    }

    public async Task<List<Order>> GetAllOrdersAsync()
    {
        return await _orderRepository.GetAllAsync();
    }
}
