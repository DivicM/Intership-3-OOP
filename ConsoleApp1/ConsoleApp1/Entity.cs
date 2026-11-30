public abstract class Entity
{

    public Guid Id { get; } = Guid.NewGuid();
    public DateTime DateOfCreation {  get; }= DateTime.Now;
    public DateTime DateOfLastChange { get; private set; } = DateTime.Now;

    protected void MakeChange()
    {
        DateOfLastChange = DateTime.Now;
    }


}