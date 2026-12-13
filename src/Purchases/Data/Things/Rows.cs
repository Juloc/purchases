using Purchases.Logic;

namespace Purchases.Things;

/// <summary>A room with how many things are in it (the rooms page, the choice of a room).</summary>
public sealed record RoomRow(Guid Id, string Name, int Sort, int ThingCount);

/// <summary>One thing of the overview: <see cref="Price"/> comes from the sum rule (<see cref="Sums"/>), null when the thing has no price yet.</summary>
public sealed record ThingRow(Guid Id, Guid? RoomId, string Title, string State, int Importance, int Quantity, int OfferCount, Price? Price);

/// <summary>The things of one room (or of no room: <see cref="RoomId"/> null) with the sums of that room.</summary>
public sealed record RoomSection(Guid? RoomId, string Name, IReadOnlyList<ThingRow> Things, Totals Totals);

/// <summary>How many things each filter of the overview shows.</summary>
public sealed record FilterCounts(int Open, int Bought, int All);

/// <summary>The overview: the sections of the filter the person chose, the sums of everything (the filter never changes them) and the counts.</summary>
public sealed record Overview(IReadOnlyList<RoomSection> Sections, Totals Total, FilterCounts Counts);

public sealed record OfferRow(Guid Id, Guid ThingId, string Title, string Url, long? PriceCents, string Note);

/// <summary>One thing with its offers, for the detail page and the forms.</summary>
public sealed record ThingDetail(Guid Id, Guid? RoomId, string RoomName, string Title, string Note, int Importance, int Quantity, string State,
    Guid? ChosenOfferId, long? PaidCents, DateOnly? BoughtOn, IReadOnlyList<OfferRow> Offers);
