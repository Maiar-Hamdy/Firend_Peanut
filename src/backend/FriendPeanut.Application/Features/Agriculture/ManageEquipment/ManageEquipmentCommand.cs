using System;

namespace FriendPeanut.Application.Features.Agriculture.ManageEquipment;

public record ManageEquipmentCommand(Guid Id, string Code, string NameAr);
