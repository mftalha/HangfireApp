namespace Company.Core.Interfaces;

public interface IScheduledJob
{
    Task ExecuteAsync();
}
