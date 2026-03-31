using FluentValidation;
using MediatR;
using TaskManager.Core.Interfaces;
using TaskManager.Service.Support.Resources;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Domain.Interfaces;
using TaskManager.Service.Support.DTOs;

namespace TaskManager.Service.Support.Commands;

public class CreateTicketRequest
{
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}

public class CreateTicketCommand : IRequest<SupportTicketDto>
{
    public Guid UserId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;

    public CreateTicketCommand(Guid userId, string subject, string body)
    {
        UserId = userId;
        Subject = subject;
        Body = body;
    }
}

public class CreateTicketCommandValidator : AbstractValidator<CreateTicketCommand>
{
    public CreateTicketCommandValidator()
    {
        RuleFor(x => x.Subject)
            .NotEmpty().WithMessage(_ => ValidationMessages.Subject_Required)
            .MaximumLength(200).WithMessage(_ => ValidationMessages.Subject_MaxLength);

        RuleFor(x => x.Body)
            .NotEmpty().WithMessage(_ => ValidationMessages.Body_Required)
            .MaximumLength(2000).WithMessage(_ => ValidationMessages.Body_MaxLength);
    }
}

public class CreateTicketCommandHandler : IRequestHandler<CreateTicketCommand, SupportTicketDto>
{
    private readonly ISupportTicketRepository _ticketRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateTicketCommandHandler(ISupportTicketRepository ticketRepository, IUnitOfWork unitOfWork)
    {
        _ticketRepository = ticketRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<SupportTicketDto> Handle(CreateTicketCommand request, CancellationToken cancellationToken)
    {
        var ticket = new SupportTicket
        {
            UserId = request.UserId,
            Subject = request.Subject,
            Body = request.Body,
            Status = TicketStatus.Open
        };

        await _ticketRepository.AddAsync(ticket);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new SupportTicketDto(
            ticket.Id, ticket.UserId, ticket.Subject, ticket.Body,
            ticket.Status.ToString(), ticket.Response,
            ticket.CreatedAt, ticket.UpdatedAt
        );
    }
}
