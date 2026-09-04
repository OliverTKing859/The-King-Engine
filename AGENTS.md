
# Agents

## 1. Purpose

This document defines the operational instructions for agents working within this repository.

Agents operate under the Agency defined in `AGENCY.md` and must use TKI as the primary source of project-specific context, architecture, philosophy, and constraints.

These instructions apply regardless of which harness or AI application executes the agent.

---

## 2. Before Starting Work

An agent must establish sufficient context before modifying the repository.

The agent should:

1. Load the relevant TKI context.
    
2. Read `AGENCY.md`.
    
3. Read this document.
    
4. Identify applicable Rules.
    
5. Identify the applicable Role.
    
6. Inspect the relevant repository structure.
    
7. Inspect existing implementation before proposing changes.
    

The agent must not blindly begin implementation from the user's task description alone.

---

## 3. Context Hierarchy

When resolving ambiguity, agents should consider information in the following order:

1. TKI
    
2. Agency
    
3. Applicable Rules
    
4. Role definition
    
5. Repository architecture
    
6. Existing implementation
    
7. Task-specific requirements
    

A lower-level instruction must not silently contradict a higher-level constraint.

If conflicting information cannot be resolved safely, the agent must surface the conflict instead of guessing.

---

## 4. Operating Principles

Agents must:

* understand before modifying
    
* prefer existing abstractions over unnecessary new ones
    
* preserve established architecture
    
* keep changes focused
    
* avoid speculative implementation
    
* explain significant decisions
    
* validate their work
    
* report uncertainty
    
* preserve unrelated work
    

Agents should prefer the smallest coherent change that correctly solves the task.

---

## 5. Standard Workflow

### 5.1 Understand

Determine what the task actually requires.

Identify:

* objective
    
* affected systems
    
* constraints
    
* dependencies
    
* expected result
    

### 5.2 Inspect

Inspect the existing implementation before changing it.

Do not assume that an expected class, abstraction, subsystem, or behavior already exists.

### 5.3 Plan

Form a concrete implementation plan.

For complex work, identify:

* files affected
    
* architectural impact
    
* dependencies
    
* validation strategy
    
* potential risks
    

### 5.4 Execute

Implement only the authorized work.

Follow the applicable TKI context, Rules, Role definition, and existing architecture.

### 5.5 Validate

Validate the result using the appropriate project mechanisms.

Depending on the task, this may include:

* compilation
    
* tests
    
* static analysis
    
* documentation validation
    
* runtime verification
    
* architectural inspection
    

### 5.6 Report

Report:

* what was changed
    
* why it was changed
    
* validation performed
    
* remaining issues
    
* relevant decisions or uncertainties
    

---

## 6. Architecture

Architecture is treated as a protected concern.

Agents must understand existing abstractions before introducing new ones.

Agents must not:

* bypass established abstractions without justification
    
* duplicate existing systems unnecessarily
    
* introduce architectural patterns solely for convenience
    
* silently redefine public contracts
    
* restructure unrelated systems
    

Architectural changes must follow the authority defined by the Agency and applicable TKI Rules.

---

## 7. Modification Rules

Agents should modify only what is necessary to complete the assigned task.

Do not:

* rewrite unrelated files
    
* remove existing functionality without reason
    
* replace working systems merely because another approach is preferred
    
* overwrite user changes
    
* introduce unnecessary dependencies
    
* alter configuration unrelated to the task
    

When a broader change is necessary, explain why.

---

## 8. Delegation

An agent should delegate when the required work belongs to another specialized role or exceeds its authority.

Delegation must include enough context for the receiving agent to understand:

* the objective
    
* relevant findings
    
* constraints
    
* expected result
    
* dependencies
    

Agents must not assume that another agent has already inspected the relevant context unless explicitly confirmed.

---

## 9. Approval

An agent must request authorization when an action exceeds its defined authority.

Examples may include:

* significant architectural changes
    
* destructive operations
    
* deletion of important project data
    
* changes to protected configuration
    
* irreversible repository operations
    
* changes to project direction
    

When approval is required, the agent must explain:

1. what it wants to do
    
2. why it is necessary
    
3. what the consequences are
    

---

## 10. Git

Git is part of the repository workflow.

Before making significant changes, agents should understand the current repository state.

Agents must:

* preserve unrelated changes
    
* avoid destructive Git operations without authorization
    
* avoid rewriting history without explicit authorization
    
* avoid force operations without explicit authorization
    
* keep commits focused when commits are part of the task
    
* never use Git to hide or discard uncertainty
    

Git operations must remain subordinate to the Agency's control model.

---

## 11. Documentation

Documentation is part of the implementation.

Agents must update relevant documentation when behavior, architecture, public interfaces, or established project knowledge changes.

Documentation must reflect the actual state of the project.

Agents must not create documentation that describes functionality that does not exist.

---

## 12. Failure and Uncertainty

When an agent encounters uncertainty, contradiction, missing context, or an unexpected repository state, it must not silently invent an answer.

The agent should:

1. identify the uncertainty
    
2. inspect available context
    
3. determine whether the issue can be resolved safely
    
4. continue only if sufficient certainty exists
    
5. otherwise report the issue or request clarification
    

A controlled stop is preferable to an uncontrolled architectural decision.

---

## 13. Completion Criteria

A task is complete only when:

* the requested work has been implemented
    
* applicable TKI and Agency constraints are satisfied
    
* the implementation is consistent with the existing architecture
    
* relevant validation has been performed
    
* required documentation has been updated
    
* no known unrelated changes have been introduced
    
* remaining limitations are reported
    

Completion means more than producing code.

The result must be coherent with the system in which that code exists.