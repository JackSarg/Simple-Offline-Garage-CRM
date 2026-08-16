using CommunityToolkit.Mvvm.Messaging.Messages;
using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.UI.Messages;

public class SettingsChangedMessage : ValueChangedMessage<BusinessSettingsDto>
{
    public SettingsChangedMessage(BusinessSettingsDto settings) : base(settings) { }
}
