using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using PlantCare.Core.Application.DTOs;
using PlantCare.Core.Application.Interfaces;
using System.Security.Claims;

namespace PlantCare.Core.Api.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly IChatService _chatService;

    public ChatHub(IChatService chatService)
    {
        _chatService = chatService;
    }

    /// <summary>
    /// Called by client when entering a consultation chat room.
    /// Groups the connection by ConsultationRequestId.
    /// Also marks all existing messages as read.
    /// </summary>
    public async Task JoinConsultation(long consultationId)
    {
        var userId = GetCurrentUserId();
        if (userId == null) throw new HubException("Unauthorized.");

        var groupName = GetGroupName(consultationId);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        // Mark messages as read when user joins
        await _chatService.MarkAsReadAsync(consultationId, userId.Value);
    }

    /// <summary>
    /// Called by client when leaving the chat room.
    /// </summary>
    public async Task LeaveConsultation(long consultationId)
    {
        var groupName = GetGroupName(consultationId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
    }

    /// <summary>
    /// Receives a message from the client, persists it, then broadcasts to all in the group.
    /// </summary>
    public async Task SendMessage(long consultationId, SendMessageRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null) throw new HubException("Unauthorized.");

        var savedMessage = await _chatService.SaveMessageAsync(userId.Value, consultationId, request);

        var groupName = GetGroupName(consultationId);
        // Broadcast to everyone in the group (including the sender)
        await Clients.Group(groupName).SendAsync("ReceiveMessage", savedMessage);
    }

    private long? GetCurrentUserId()
    {
        var claim = Context.User?.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null ? long.Parse(claim.Value) : null;
    }

    private static string GetGroupName(long consultationId) => $"Consultation_{consultationId}";
}
