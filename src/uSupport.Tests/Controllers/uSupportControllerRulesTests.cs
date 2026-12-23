using System.Reflection;
using uSupport.Constants;
using uSupport.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

namespace uSupport.Tests.Controllers
{
	public class uSupportControllerRulesTests
	{
		private static readonly string[] MutatingMethods = ["POST", "PUT", "PATCH", "DELETE"];

		// Any backoffice user can raise a ticket and comment on one.
		private static readonly string[] OpenToEveryUser =
		[
			"uSupportTicketController.Create",
			"uSupportTicketCommentController.Create"
		];

		private static readonly Type[] Controllers = typeof(uSupportControllerBase).Assembly.GetTypes()
			.Where(x => !x.IsAbstract && typeof(ControllerBase).IsAssignableFrom(x))
			.ToArray();

		private static readonly MethodInfo[] Actions = Controllers
			.SelectMany(x => x.GetMethods(BindingFlags.Public | BindingFlags.Instance))
			.Where(x => x.DeclaringType!.Assembly == typeof(uSupportControllerBase).Assembly
				&& !x.IsDefined(typeof(NonActionAttribute)))
			.ToArray();

		[Test]
		public void Controllers_inherit_the_base_class()
			=> Assert.That(Controllers.Where(x => !x.IsSubclassOf(typeof(uSupportControllerBase))), Is.Empty);

		[Test]
		public void Actions_declare_their_responses()
			=> Assert.That(Actions.Where(x => !x.IsDefined(typeof(ProducesResponseTypeAttribute))).Select(Name), Is.Empty);

		[Test]
		public void Mutations_require_section_access()
			=> Assert.That(Actions.Where(x => IsMutation(x) && !RequiresSectionAccess(x)).Select(Name), Is.EquivalentTo(OpenToEveryUser));

		private static string Name(MethodInfo action) => $"{action.ReflectedType!.Name}.{action.Name}";

		// An action without a declared HTTP method answers all of them.
		private static bool IsMutation(MethodInfo action)
		{
			var methods = action.GetCustomAttributes().OfType<IActionHttpMethodProvider>().SelectMany(x => x.HttpMethods).ToArray();
			return methods.Length == 0 || methods.Intersect(MutatingMethods, StringComparer.OrdinalIgnoreCase).Any();
		}

		// [AllowAnonymous] switches off every [Authorize].
		private static bool RequiresSectionAccess(MethodInfo action)
		{
			var attributes = action.GetCustomAttributes().Concat(action.ReflectedType!.GetCustomAttributes()).ToArray();
			return attributes.OfType<AuthorizeAttribute>().Any(x => x.Policy == uSupportConstants.uSupportSectionAccess)
				&& !attributes.OfType<IAllowAnonymous>().Any();
		}
	}
}
