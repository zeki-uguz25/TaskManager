using FluentValidation;
using MediatR;
using TaskManager.Core.Exception;
using TaskManager.Core.Exception.Resources;
using TaskManager.Core.Extension;
using TaskManager.Service.Support.Resources;
using TaskManager.Core.Interfaces;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Support.DTOs;

namespace TaskManager.Service.Support.Commands;

public class RespondToTicketRequest
{
    public string Response { get; set; } = string.Empty;
}

public class RespondToTicketCommand : IRequest<SupportTicketDto>
{
    public Guid TicketId { get; set; }
    public string Response { get; set; } = string.Empty;

    public RespondToTicketCommand(Guid ticketId, string response)
    {
        TicketId = ticketId;
        Response = response;
    }
}

public class RespondToTicketCommandValidator : AbstractValidator<RespondToTicketCommand>
{
    public RespondToTicketCommandValidator()
    {
        RuleFor(x => x.Response)
            .NotEmpty().WithMessage(_ => ValidationMessages.Response_Required)
            .MaximumLength(2000).WithMessage(_ => ValidationMessages.Response_MaxLength);
    }
}

public class RespondToTicketCommandHandler : IRequestHandler<RespondToTicketCommand, SupportTicketDto>
{
    private readonly ISupportTicketRepository _ticketRepository;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;

    public RespondToTicketCommandHandler(ISupportTicketRepository ticketRepository, INotificationService notificationService, IUnitOfWork unitOfWork)
    {
        _ticketRepository = ticketRepository;
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
    }

    public async Task<SupportTicketDto> Handle(RespondToTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketRepository.GetByIdAsync(request.TicketId);
        (ticket is null).IfTrueThrow(() => new NotFoundException(SharedResource.Support_Ticket_NotFound));

        (ticket!.Status == TicketStatus.Closed)
            .IfTrueThrow(() => new ConflictException(SharedResource.Support_Ticket_AlreadyClosed));

        ticket.Response = request.Response;
        ticket.Status = TicketStatus.Answered;

        _ticketRepository.Update(ticket);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAsync(
            ticket.UserId,
            "Destek Talebinize Yanıt Geldi",
            $"'{ticket.Subject}' başlıklı destek talebinize yanıt verildi.",
            NotificationType.SupportTicketResponded,
            cancellationToken);

        return new SupportTicketDto(
            ticket.Id, ticket.UserId, ticket.Subject, ticket.Body,
            ticket.Status.ToString(), ticket.Response,
            ticket.CreatedAt, ticket.UpdatedAt
        );
    }
}
