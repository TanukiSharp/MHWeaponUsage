using System;
using System.Windows.Input;

namespace MHWWeaponUsage;

/// <summary>
/// An <see cref="ICommand"/> that maps to a delegate method.
/// </summary>
public class AnonymousCommand : ICommand
{
    private readonly Action<object?> execute;
    private readonly Predicate<object?> canExecute;

    /// <summary>
    /// Initializes the <see cref="AnonymousCommand"/> instance.
    /// </summary>
    /// <param name="execute">The delegate method to be executed when command is executed.</param>
    public AnonymousCommand(Action execute)
        : this(_ => execute())
    {
        ArgumentNullException.ThrowIfNull(execute);
    }

    /// <summary>
    /// Initializes the <see cref="AnonymousCommand"/> instance.
    /// </summary>
    /// <param name="execute">The delegate method to be executed when command is executed.</param>
    public AnonymousCommand(Action<object?> execute)
        : this(execute, _ => true)
    {
    }

    /// <summary>
    /// Initializes the <see cref="AnonymousCommand"/> instance.
    /// </summary>
    /// <param name="execute">The delegate method to be executed when command is executed.</param>
    /// <param name="canExecute">The delegate method to be executed to check for execution validity.</param>
    public AnonymousCommand(Action<object?> execute, Predicate<object?> canExecute)
    {
        ArgumentNullException.ThrowIfNull(execute);
        ArgumentNullException.ThrowIfNull(canExecute);

        this.execute = execute;
        this.canExecute = canExecute;
    }

    /// <summary>
    /// Gets or sets whether the command execution is available or not.
    /// </summary>
    public bool IsEnabled
    {
        get;
        set
        {
            if (field == value)
                return;

            field = value;
            CommandManager.InvalidateRequerySuggested();
        }
    } = true;

    /// <summary>
    /// Checks if command can be executed or not.
    /// </summary>
    /// <param name="parameter">The custom parameter to check execution upon.</param>
    /// <returns>Returns true if the command can be executed, false otherwise.</returns>
    public bool CanExecute(object? parameter) => IsEnabled && canExecute(parameter);

    /// <summary>
    /// Executes the command.
    /// </summary>
    /// <param name="parameter">The custom parameter to provide to the command at execution time.</param>
    public void Execute(object? parameter) => execute(parameter);

    /// <summary>
    /// Raised when command execution availability changes.
    /// </summary>
    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }
}
