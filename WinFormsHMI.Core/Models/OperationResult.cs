// 本项目为独立开发，参考了 PLC-CommunTools、HslCommunication 等开源项目的架构思想

namespace WinFormsHMI.Core.Models;

public class OperationResult
{
    public bool IsSuccess { get; set; }
    public string Message { get; set; } = string.Empty;
    public int ErrorCode { get; set; }

    public static OperationResult Success(string message = "操作成功") => new() { IsSuccess = true, Message = message };
    public static OperationResult Fail(string message, int errorCode = -1) => new() { IsSuccess = false, Message = message, ErrorCode = errorCode };
}

public class OperationResult<T> : OperationResult
{
    public T? Data { get; set; }

    public static OperationResult<T> Success(T data, string message = "操作成功") => new() { IsSuccess = true, Message = message, Data = data };
    public static new OperationResult<T> Fail(string message, int errorCode = -1) => new() { IsSuccess = false, Message = message, ErrorCode = errorCode };
}
