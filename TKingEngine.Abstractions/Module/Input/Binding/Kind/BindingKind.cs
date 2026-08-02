namespace TKingEngine.Abstractions.Module.Input.Binding.Kind
{
    /// <summary>
    ///     📑 <b>Classification enum</b> defining the structural input type for bindings within the input system.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         This enumeration categorizes bindings to establish clean separation of execution paths 
    ///         inside the input processing backend.
    ///     </para>
    ///     <para>
    ///         Evaluating distinct binding models separately optimizes hot-path performance:
    ///         <list type="bullet">
    ///             <item>
    ///                 <description><i><see cref="Button"/></i> — Evaluates boolean state transitions (pressed, held, released).</description>
    ///             </item>
    ///             <item>
    ///                 <description><i><see cref="Axis"/></i> — Evaluates continuous single-axis floating-point data.</description>
    ///             </item>
    ///         </list>
    ///     </para>
    ///     <para>
    ///         🚀 This explicit separation avoids runtime polymorphic dispatch and maintains cache-friendly iteration across input buffers.
    ///     </para>
    /// </remarks>
    public enum BindingKind
    {
        /// <summary>🎚️ <i>Digital button input binding evaluated via discrete boolean state transitions.</i></summary>
        Button,
        /// <summary>🕹️ <i>Analog axis input binding producing continuous floating-point values in range [-1.0, 1.0].</i></summary>
        Axis
    }
}
