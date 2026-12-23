using uSupport.Dtos.Tables;
using uSupport.Migrations.Schemas;

namespace uSupport.Services.Interfaces
{
	public interface IuSupportSettingsService
	{
		Task SendEmail(string toAddress, string subject, string templateViewPath, object model);
		/// <summary>
		/// Sends an email. A failure is logged and returned as false, never thrown.
		/// </summary>
		Task<bool> TrySendEmail(string toAddress, string subject, string templateViewPath, object model);
		uSupportSettings? GetSettings();
		uSupportSettings? Get(Guid id);
		uSupportSettings Create(uSupportSettingsSchema settings);
		uSupportSettings Update(uSupportSettingsSchema settings);
		void Delete(Guid id);
	}
}