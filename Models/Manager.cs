namespace EfCore_Assignment4.Models
{
    public class Manager
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }   // حرف كبير + string
        public DateTime HireDate { get; set; }

        // FK + Navigation للـ Branch (الـ FK هنا في Manager)
        public string BranchCode { get; set; }
        public Branch Branch { get; set; }
    }
}