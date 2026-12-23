using NPoco;
using uSupport.Dtos;
using uSupport.Extensions;
using uSupport.Dtos.Tables;
using uSupport.Notifications;
using Umbraco.Cms.Core.Events;
using uSupport.Migrations.Schemas;
using uSupport.Services.Interfaces;
using Umbraco.Cms.Infrastructure.Scoping;
using static uSupport.Helpers.uSupportPageHelper;
using static uSupport.Constants.uSupportConstants;

namespace uSupport.Services
{
	public class uSupportTicketService : uSupportServiceBase<uSupportTicket, uSupportTicketSchema>, IuSupportTicketService
	{
		private readonly IEventAggregator _eventAggregator;
		private readonly IuSupportTicketStatusService _uSupportTicketStatusService;
		private readonly IuSupportTicketCommentService _uSupportTicketCommentService;
		private readonly IuSupportTicketHistoryService _uSupportTicketHistoryService;

		public uSupportTicketService(IEventAggregator eventAggregator,
			IScopeProvider scopeProvider,
			IScopeAccessor scopeAccessor,
			IuSupportTicketStatusService uSupportTicketStatusService,
			IuSupportTicketCommentService uSupportTicketCommentService,
			IuSupportTicketHistoryService uSupportTicketHistoryService) : base(TicketTableAlias, scopeProvider, scopeAccessor)
		{
			_eventAggregator = eventAggregator;
			_uSupportTicketStatusService = uSupportTicketStatusService;
			_uSupportTicketCommentService = uSupportTicketCommentService;
			_uSupportTicketHistoryService = uSupportTicketHistoryService;
		}

		public IEnumerable<uSupportTicket> GetAll()
		{
			var context = GetScope();
			try
			{
				var sql = new Sql()
								.Select("*")
								.From(TicketTableAlias)
								.OrderBy("LastUpdated DESC");

				return context.Scope.Database.Fetch<uSupportTicket>(sql);
			}
			finally
			{
				if (context.Created)
					context.Scope.Dispose();
			}
		}

		public IEnumerable<uSupportTicket> GetByTypeId(Guid typeId) => GetByColumn("TypeId", typeId);

		public IEnumerable<uSupportTicket> GetByStatusId(Guid statusId) => GetByColumn("StatusId", statusId);

		private IEnumerable<uSupportTicket> GetByColumn(string column, Guid id)
		{
			var context = GetScope();
			try
			{
				var sql = new Sql()
								.Select("*")
								.From(TicketTableAlias)
								.Where($"{column} = UPPER('{id}')")
								.OrderBy("LastUpdated DESC");

				return context.Scope.Database.Fetch<uSupportTicket>(sql);
			}
			finally
			{
				if (context.Created)
					context.Scope.Dispose();
			}
		}

		public uSupportPage<uSupportTicket> GetPagedActiveTickets(long page, string? searchTerm = null, uSupportSort? sort = null)
		{
			var context = GetScope();
			try
			{
				var statuses = _uSupportTicketStatusService.GetActiveStatuses().ConvertStatusesToSql();

				var sql = new Sql()
					.Select("*")
					.From(TicketTableAlias)
					.GetFullTicket()
					.Where($"{TicketTableAlias}.StatusId IN ({statuses})");

				var sqlCount = new Sql()
					.Select($"COUNT({TicketTableAlias}.Id)")
					.From(TicketTableAlias)
					.Where($"{TicketTableAlias}.StatusId IN ({statuses})");

				if (!string.IsNullOrWhiteSpace(searchTerm))
				{
					string searchPattern = $"{TicketTableAlias}.Title LIKE @0 OR {TicketTableAlias}.Summary LIKE @0 OR {TicketTableAlias}.ExternalTicketId LIKE @0";
					sql.Where(searchPattern, $"%{searchTerm}%");
					sqlCount.Where(searchPattern, $"%{searchTerm}%");
				}

				sql.OrderBy(GetOrderBy(sort, "LastUpdated"));

				var ticketCount = context.Scope.Database.Fetch<int>(sqlCount).FirstOrDefault();
				var tickets = context.Scope.Database.SkipTake<uSupportTicket>((page - 1) * PageSize, PageSize, sql);

				return MapPageToUSupportPage(tickets, ticketCount, page, PageSize);
			}
			finally
			{
				if (context.Created)
					context.Scope.Dispose();
			}

		}

		public uSupportPage<uSupportTicket> GetPagedResolvedTickets(long page, string? searchTerm = null, uSupportSort? sort = null)
		{
			var context = GetScope();
			try
			{
				var statuses = _uSupportTicketStatusService.GetResolvedStatuses().ConvertStatusesToSql();
				var sql = new Sql()
					.Select("*")
					.From(TicketTableAlias)
					.GetFullTicket()
					.Where($"{TicketTableAlias}.StatusId IN ({statuses})");

				var sqlCount = new Sql()
					.Select($"COUNT({TicketTableAlias}.Id)")
					.From(TicketTableAlias)
					.Where($"{TicketTableAlias}.StatusId IN ({statuses})");

				if (!string.IsNullOrWhiteSpace(searchTerm))
				{
					string searchPattern = $"{TicketTableAlias}.Title LIKE @0 OR {TicketTableAlias}.Summary LIKE @0 OR {TicketTableAlias}.ExternalTicketId LIKE @0";
					sql.Where(searchPattern, $"%{searchTerm}%");
					sqlCount.Where(searchPattern, $"%{searchTerm}%");
				}

				sql.OrderBy(GetOrderBy(sort, "Resolved"));

				var ticketCount = context.Scope.Database.Fetch<int>(sqlCount).FirstOrDefault();
				var tickets = context.Scope.Database.SkipTake<uSupportTicket>((page - 1) * PageSize, PageSize, sql);

				return MapPageToUSupportPage(tickets, ticketCount, page, PageSize);
			}
			finally
			{
				if (context.Created)
					context.Scope.Dispose();
			}
		}

		private static readonly HashSet<string> SortableColumns = new(StringComparer.OrdinalIgnoreCase)
		{
			"StatusId", "TypeId", "ExternalTicketId", "Title", "Submitted", "Resolved", "LastUpdated", "LastUpdatedBy"
		};

		/// <summary>
		/// Builds the ORDER BY clause. Only whitelisted column names reach the SQL.
		/// </summary>
		public static string GetOrderBy(uSupportSort? sort, string defaultColumn)
		{
			var column = sort?.ColumnName != null && SortableColumns.TryGetValue(sort.ColumnName, out var match) ? match : defaultColumn;
			var direction = sort == null || sort.Descending ? "DESC" : "ASC";

			return $"{TicketTableAlias}.{column} {direction}";
		}

		public bool AnyResolvedTickets()
		{
			var context = GetScope();
			try
			{
				var statuses = _uSupportTicketStatusService.GetResolvedStatuses().ConvertStatusesToSql();
				var sqlCount = new Sql()
					.Select($"COUNT({TicketTableAlias}.Id)")
					.From(TicketTableAlias)
					.Where($"{TicketTableAlias}.StatusId IN ({statuses})");

				return context.Scope.Database.ExecuteScalar<int>(sqlCount) > 0;
			}
			finally
			{
				if (context.Created)
					context.Scope.Dispose();
			}
		}

		public override uSupportTicket? Get(Guid id)
		{
			var context = GetScope();
			try
			{
				var sql = new Sql()
								.Select("*")
								.From(TicketTableAlias)
								.GetFullTicket()
								.Where($"{TicketTableAlias}.Id = UPPER('{id}')");

				return context.Scope.Database.Fetch<uSupportTicket>(sql).FirstOrDefault();
			}
			finally
			{
				if (context.Created)
					context.Scope.Dispose();
			}
		}

		public override uSupportTicket Create(uSupportTicketSchema dto)
		{
			var ticket = base.Create(dto);

			_eventAggregator.Publish(new CreateTicketNotification(ticket));

			return ticket;
		}

		public override uSupportTicket Update(uSupportTicketSchema dto)
		{
			var context = GetScope();
			try
			{
				context.Scope.Database.Update(dto);

				if (context.Created)
					context.Scope.Complete();
			}
			finally
			{
				if (context.Created)
					context.Scope.Dispose();
			}

			var ticket = Get(dto.Id) ?? throw new InvalidOperationException($"Failed to update ticket: no row with Id {dto.Id}.");
			_eventAggregator.Publish(new UpdateTicketNotification(ticket));

			return ticket;
		}

		public override void Delete(Guid id)
		{
			var context = GetScope();

			try
			{
				var ticket = Get(id);
				if (ticket == null)
					return;

				base.Delete(id);

				_uSupportTicketCommentService.DeleteByTicketId(id);
				_uSupportTicketHistoryService.DeleteByTicketId(id);

				_eventAggregator.Publish(new DeleteTicketNotification(ticket));

				if (context.Created)
					context.Scope.Complete();
			}
			finally
			{
				if (context.Created)
					context.Scope.Dispose();
			}
		}
	}
}