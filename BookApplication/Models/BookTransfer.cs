namespace BookApplication.Models
{
    public class BookTransfer
    {
        //id, book_id, from_branch_id, to_branch_id, quantity, status, created_at, `closed_at` 
        public Guid id { get; set; }

        public Guid book_id { get; set; }

        public Guid from_branch_id { get; set; }

        public Guid to_branch_id { get; set; }

        public Status TotalCopies { get; set; }

        public DateTime created_at { get; set; }

        public DateTime closed_at { get; set; }
    }
}
