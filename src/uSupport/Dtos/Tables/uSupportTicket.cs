using NPoco;
using uSupport.Dtos;

namespace uSupport.Dtos.Tables
{
	public class uSupportTicket
	{
        public Guid Id { get; set; }
		public string Title { get; set; }
		public string Summary { get; set; }
		public Guid TypeId { get; set; }
		public uSupportTicketType? Type { get; set; }
		public Guid StatusId { get; set; }
		public uSupportTicketStatus? Status{ get; set; }
		public int AuthorId { get; set; }

		[ResultColumn]
		public uSupportUser? Author { get; set; }
        public DateTime Submitted { get; set; }
		public DateTime? Resolved { get; set; }
		public string? LastUpdatedBy { get; set; }
		public DateTime? LastUpdated { get; set; }
		public string ExternalTicketId { get; set; }
		public string? PropertyValue { get; set; }
		public string? InternalComment { get; set; }
		public IEnumerable<uSupportTicketComment>? Comments { get; set; }

		/// <summary>
		/// Set on the response when an update was asked to email the author; otherwise null.
		/// </summary>
		[ResultColumn]
		public bool? EmailSent { get; set; }
	}
}