using DevMania.Domain.Common;
using DevMania.Domain.Enums;

namespace DevMania.Domain.Entities;

public class Friendship
{
    private Friendship()
    {
    }

    public Guid Id { get; private set; }
    public Guid RequesterId { get; private set; }
    public Guid AddresseeId { get; private set; }
    public FriendshipStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? RespondedAt { get; private set; }

    // Par ordenado: um índice único impede dois convites entre as mesmas pessoas, em qualquer sentido.
    public Guid UserLow { get; private set; }
    public Guid UserHigh { get; private set; }

    public static Friendship Invite(Guid requesterId, Guid addresseeId, DateTime nowUtc)
    {
        if (requesterId == addresseeId)
        {
            throw new DomainException("Você não pode convidar a si mesmo.", "friend_self");
        }

        var (low, high) = requesterId.CompareTo(addresseeId) < 0 ? (requesterId, addresseeId) : (addresseeId, requesterId);
        return new Friendship
        {
            Id = Guid.NewGuid(),
            RequesterId = requesterId,
            AddresseeId = addresseeId,
            Status = FriendshipStatus.Pending,
            CreatedAt = nowUtc,
            UserLow = low,
            UserHigh = high
        };
    }

    public bool Involves(Guid userId) => RequesterId == userId || AddresseeId == userId;

    public Guid OtherThan(Guid userId) => RequesterId == userId ? AddresseeId : RequesterId;

    public void Accept(Guid userId, DateTime nowUtc)
    {
        if (userId != AddresseeId || Status != FriendshipStatus.Pending)
        {
            throw new DomainException("Este convite não está aguardando a sua resposta.", "friend_invite_closed");
        }

        Status = FriendshipStatus.Accepted;
        RespondedAt = nowUtc;
    }
}
