using uSupport.Migrations;

namespace uSupport.Tests.Migrations
{
	public class uSupportMigrationPlanTests
	{
		// Installed sites store the last key they ran, typos included, and can't start if it leaves the plan. Only add at the end.
		private static readonly string[] StateKeys =
		[
			"",
			"uSupport-ticket-comment",
			"uSupport-ticket-type",
			"uSupport-ticket-status",
			"uSupport-ticket",
			"uSupport-ticket-status-type-guid-update",
			"uSupport-add-section-for-admin-update",
			"uSuppor-create-ticket-history",
			"uSuppor-remove-orphan-comments",
			"uSupport-add-last-updated-to-tickets",
			"uSupport-add-internal-comment-column",
			"uSupport-settings",
			"uSupport-17-data-type-key",
			"uSupport-17-content-picker-values"
		];

		[Test]
		public void State_keys_keep_their_names_and_order()
		{
			var transitions = new uSupportMigrationPlan().Transitions;

			var keys = new List<string> { "" };
			while (transitions[keys[^1]] is { } next)
				keys.Add(next.TargetState);

			Assert.That(keys, Is.EqualTo(StateKeys));
		}
	}
}
