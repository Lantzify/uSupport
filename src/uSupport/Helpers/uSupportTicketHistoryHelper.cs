using uSupport.Dtos.Tables;

namespace uSupport.Helpers
{
	public static class uSupportTicketHistoryHelper
	{
		/// <summary>
		/// Removes internal comments from a history entry. ChangesJson holds them too, so it goes as well.
		/// </summary>
		public static void HideInternalComment(this uSupportTicketHistory item)
		{
			item.Changes = item.Changes?.Where(x => x.Field != "InternalComment").ToList();
			item.ChangesJson = null;
		}
	}
}
