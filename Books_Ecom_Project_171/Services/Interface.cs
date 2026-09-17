using System.Threading.Tasks;

namespace Books_Ecom_Project_171.Services;

public interface ISmsSender
{
    Task SendSmsAsync(string number, string message);
}