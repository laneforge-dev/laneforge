import agent from "../../../../locales/en/agent.json";
import common from "../../../../locales/en/common.json";
import git from "../../../../locales/en/git.json";
import lane from "../../../../locales/en/lane.json";
import task from "../../../../locales/en/task.json";
import validation from "../../../../locales/en/validation.json";
import ui from "./messages.en.json";

export const backendMessageFiles = { agent, common, git, lane, task, validation };

export const backendMessages = { ...agent, ...common, ...git, ...lane, ...task, ...validation };

export const messages = { ...backendMessages, ...ui };

export type MessageKey = keyof typeof messages;
