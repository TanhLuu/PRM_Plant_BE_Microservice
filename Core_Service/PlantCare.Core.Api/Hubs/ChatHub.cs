using PlantCare.Shared.Common;
using PlantCare.Shared.Web;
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
        var userId = Context.User!.GetUserId();
        await RunAsync(() => _chatService.EnsureParticipantAsync(userId, consultationId));
        await Groups.AddToGroupAsync(Context.ConnectionId, GetGroupName(consultationId));

        // Mark messages as read when user joins
        await _chatService.MarkAsReadAsync(consultationId, userId);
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
        var userId = Context.User!.GetUserId();
        ChatMessageDto savedMessage = null!;
        await RunAsync(async () =>
            savedMessage = await _chatService.SaveMessageAsync(userId, consultationId, request));

        var groupName = GetGroupName(consultationId);
        // Broadcast to everyone in the group (including the sender)
        await Clients.Group(groupName).SendAsync("ReceiveMessage", savedMessage);
    }

    /// <summary>Passes on the reasons meant for the client; SignalR hides all other errors.</summary>
    private static async Task RunAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or NotFoundException or ArgumentException)
        {
            throw new HubException(ex.Message);
        }
    }

    private static string GetGroupName(long consultationId) => $"Consultation_{consultationId}";
}
