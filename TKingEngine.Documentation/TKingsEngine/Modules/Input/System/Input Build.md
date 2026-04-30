```mermaid
graph TB

	OS{OS} --Silk.NET--> De[Devices]
    
    subgraph DE[Devices]
    De --Silk.NET.Input--> DK([Keyboard])       --KeyConverter     -->IS[Input State]
    De --Silk.NET.Input--> DM([Mouse])          --MouseConverter   -->IS
    De --Silk.NET.Input--> DG([Gamepad])        --GamepadConverter -->IS
    De --Silk.NET.Input--> DAG([Gamepad Axis])  --GamepadConverter -->IS
    end

    DE --> IAN(Input Analyzer) --> BD


    subgraph BD[Bindings]
        KB(Key Binding)           --> IB(Input Binding)
        MB(Mouse Binding)         --> IB
        GB(Gamepad Binding)       --> IB
        GAB(Gamepad Axis Binding) --> IB
    end
    
    BD --> IA(Input Action)
    IA --> IAM(Input Action Maps)
    IAM --> IR(Input Registry)
    IR --> IM(Input Manager)
```