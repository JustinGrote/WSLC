using System.ComponentModel;
using System.Management.Automation;
using System.Text;
using System.Text.Json;

using Microsoft.WSL.Containers;

using WslContainer = Microsoft.WSL.Containers.Container;

namespace WSLC.PowerShell;

public sealed class ContainerJob : Job2
{
  private readonly WslContainer _container;
  private bool _processExited;

  public ContainerJob(WslContainer container)
      : base($"Start-WSLContainer {container.Id}", GetContainerName(container))
  {
    _container = container;
    SetJobState(JobState.NotStarted);
  }

  public override string StatusMessage
  {
    get
    {
      return JobStateInfo.State switch
      {
        JobState.Completed => "Process exited successfully.",
        JobState.Failed => "Process exited with an error.",
        JobState.Stopped => "Process stopped.",
        JobState.Running => "Process running.",
        _ => "Process not started."
      };
    }
  }
  public override bool HasMoreData
  {
    get
    {
      return Output.Count > 0 || Error.Count > 0;
    }
  }
  public override string Location { get; } = "localhost";

  public override void StartJob()
  {
    StartJobAsync();
  }

  public override void StartJobAsync()
  {
    SetJobState(JobState.Running);

    try
    {
      var initProcess = _container.InitProcess;
      initProcess.OutputReceived += OnOutputReceived;
      initProcess.ErrorReceived += OnErrorReceived;
      initProcess.Exited += OnExited;
      _container.Start();
      _ = PollExitedStateAsync();
      OnStartJobCompleted(new AsyncCompletedEventArgs(null, false, null));
    }
    catch (Exception exception)
    {
      if (!TrySetExitedState())
      {
        if (!_processExited)
        {
          _ = PollExitedStateAsync(exception);
        }
      }
      Output.Complete();
      Error.Complete();
      OnStartJobCompleted(new AsyncCompletedEventArgs(exception, false, null));
    }
  }

  private void OnOutputReceived(byte[] data)
  {
    var text = Encoding.UTF8.GetString(data);
    if (!string.IsNullOrEmpty(text))
    {
      Output.Add(new PSObject(text));
    }
  }

  private void OnErrorReceived(byte[] data)
  {
    var text = Encoding.UTF8.GetString(data);
    if (!string.IsNullOrEmpty(text))
    {
      Error.Add(new ErrorRecord(
          new InvalidOperationException(text),
          "WSLContainerStderr",
          ErrorCategory.NotSpecified,
          _container));
      if (JobStateInfo.State == JobState.Completed)
      {
        SetJobState(JobState.Failed);
      }
    }
  }

  private void OnExited(int exitCode)
  {
    _processExited = true;
    SetJobState((exitCode == 0 || exitCode == -1) && Error.Count == 0
        ? JobState.Completed
        : JobState.Failed);
    Output.Complete();
    Error.Complete();
  }

  private bool TrySetExitedState()
  {
    try
    {
      var initProcess = _container.InitProcess;
      if (initProcess.State == ProcessState.Exited
          && initProcess.ExitCode == 0
          && Error.Count == 0)
      {
        SetJobState(JobState.Completed);
        Output.Complete();
        Error.Complete();
        return true;
      }

      var json = _container.Inspect();
      using var document = JsonDocument.Parse(json);
      if (!document.RootElement.TryGetProperty("State", out var state))
      {
        return false;
      }

      var status = state.TryGetProperty("Status", out var statusElement)
        ? statusElement.GetString()
        : null;
      if (string.Equals(status, "exited", StringComparison.OrdinalIgnoreCase)
          && Error.Count == 0)
      {
        SetJobState(JobState.Completed);
        return true;
      }
    }
    catch
    {
    }

    return false;
  }

  private async Task PollExitedStateAsync(Exception? startException = null)
  {
    for (var attempt = 0; attempt < 100; attempt++)
    {
      await Task.Delay(50);
      if (TrySetExitedState())
      {
        return;
      }
    }

    if (startException is not null && Error.Count == 0)
    {
      SetJobState(JobState.Failed, startException);
    }
    else if (Error.Count > 0)
    {
      SetJobState(JobState.Failed);
    }
  }

  public override void StopJob(bool force, string reason)
  {
    try
    {
      _container.Stop(Signal.SIGTERM, TimeSpan.FromSeconds(10));
      SetJobState(JobState.Stopped);
      Output.Complete();
      Error.Complete();
    }
    catch (Exception exception)
    {
      SetJobState(JobState.Failed, exception);
    }
  }

  public override void StopJobAsync(bool force, string reason)
  {
    try
    {
      StopJob(force, reason);
      OnStopJobCompleted(new AsyncCompletedEventArgs(null, false, null));
    }
    catch (Exception exception)
    {
      OnStopJobCompleted(new AsyncCompletedEventArgs(exception, false, null));
    }
  }

  public override void StopJobAsync()
  {
    StopJobAsync(false, string.Empty);
  }

  public override void SuspendJob()
  {
    throw new PSNotSupportedException("Suspending WSL containers is not supported.");
  }

  public override void SuspendJobAsync()
  {
    throw new PSNotSupportedException("Suspending WSL containers is not supported.");
  }

  public override void SuspendJob(bool force, string reason)
  {
    throw new PSNotSupportedException("Suspending WSL containers is not supported.");
  }

  public override void SuspendJobAsync(bool force, string reason)
  {
    throw new PSNotSupportedException("Suspending WSL containers is not supported.");
  }

  public override void ResumeJob()
  {
    throw new PSNotSupportedException("Resuming suspended WSL containers is not supported.");
  }

  public override void ResumeJobAsync()
  {
    throw new PSNotSupportedException("Resuming suspended WSL containers is not supported.");
  }

  public override void UnblockJob()
  {
    throw new PSNotSupportedException("Unblocking WSL containers is not supported.");
  }

  public override void UnblockJobAsync()
  {
    throw new PSNotSupportedException("Unblocking WSL containers is not supported.");
  }

  public override void StopJob() => StopJob(false, string.Empty);

  private static string GetContainerName(WslContainer container)
  {
    try
    {
      var name = GetWslContainerCommand.ReadInspect(container).Name?.TrimStart('/');
      if (!string.IsNullOrEmpty(name))
      {
        return name;
      }
    }
    catch
    {
    }

    return container.Id;
  }
}