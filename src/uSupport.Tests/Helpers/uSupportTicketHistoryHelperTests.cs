using uSupport.Dtos;
using uSupport.Dtos.Tables;
using uSupport.Helpers;

namespace uSupport.Tests.Helpers
{
	public class uSupportTicketHistoryHelperTests
	{
		[Test]
		public void HideInternalComment_RemovesItFromChangesAndJson()
		{
			var item = new uSupportTicketHistory
			{
				ChangesJson = "[{\"Field\":\"InternalComment\",\"New\":\"secret\"}]",
				Changes = [new uSupportChange { Field = "Status" }, new uSupportChange { Field = "InternalComment", New = "secret" }]
			};

			item.HideInternalComment();

			Assert.That(item.Changes!.Select(x => x.Field), Is.EqualTo(new[] { "Status" }));
			Assert.That(item.ChangesJson, Is.Null);
		}
	}
}
